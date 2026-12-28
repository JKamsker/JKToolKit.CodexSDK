"""Execute workflow shell guards without contacting GitHub or publishing packages."""

from __future__ import annotations

import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import textwrap
import unittest


WORKFLOWS = Path(__file__).resolve().parents[1] / "workflows"


def step_script(workflow: str, name: str, key: str = "run") -> str:
    """Read a literal step script; fail if the workflow changes its representation."""
    text = (WORKFLOWS / workflow).read_text()
    step = text.split(f"      - name: {name}\n", 1)[1].split("\n      - name:", 1)[0]
    match = re.search(rf"^\s+{key}: \|\n((?:[ ]+[^\n]*\n|\n)+)", step, re.MULTILINE)
    if match is None:
        raise AssertionError(f"No literal {key} script in {name}")
    # The next job/step is less indented than the script.
    lines = match[1].splitlines()
    indent = len(lines[0]) - len(lines[0].lstrip())
    body = []
    for line in lines:
        if line.strip() and len(line) - len(line.lstrip()) < indent:
            break
        body.append(line)
    return textwrap.dedent("\n".join(body))


class WorkflowShellTests(unittest.TestCase):
    def test_home_mounts_and_artifact_roots(self) -> None:
        for name in ("daily-repo-status", "codex-sdk-parity-pass", "codex-sdk-parity-coderabbit-fix"):
            compiled = (WORKFLOWS / f"{name}.lock.yml").read_text()
            commands = [line for line in compiled.splitlines() if "awf --config" in line]
            self.assertEqual(2, len(commands))
            for command in commands:
                self.assertIn('--mount "${RUNNER_TEMP}/gh-aw:${RUNNER_TEMP}/gh-aw:ro"', command)
                self.assertIn('--mount "${RUNNER_TEMP}/gh-aw/codex-home:${RUNNER_TEMP}/gh-aw/codex-home:rw"', command)
            artifact = compiled.split("      - name: Upload agent artifacts\n", 1)[1].split("\n  conclusion:", 1)[0]
            paths = artifact.split("          path: |\n", 1)[1].split("          if-no-files-found:", 1)[0]
            paths = [line.strip() for line in paths.splitlines() if line.strip() and not line.strip().startswith("!")]
            self.assertEqual("/tmp/gh-aw", os.path.commonpath(paths))
            self.assertIn("/tmp/gh-aw/codex-logs/", paths)
            self.assertIn("/tmp/gh-aw/aw-*.patch", paths)

    def test_log_staging_copies_logs_and_allows_missing_directory(self) -> None:
        source = (WORKFLOWS / "codex-sdk-parity-pass.md").read_text()
        script = textwrap.dedent(source.split("  - name: Stage Codex logs\n", 1)[1]
                                 .split("    run: |\n", 1)[1].split("\n  - name:", 1)[0])
        destination = self.root / "staged-logs"
        script = script.replace("/tmp/gh-aw/codex-logs", str(destination))
        result = self.run_script(script, RUNNER_TEMP=str(self.root))
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertFalse(destination.exists())
        log = self.root / "gh-aw/codex-home/logs/agent.log"
        log.parent.mkdir(parents=True)
        log.write_text("diagnostic")
        result = self.run_script(script, RUNNER_TEMP=str(self.root))
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual("diagnostic", (destination / "agent.log").read_text())

    def test_agent_workflows_can_read_ci_details(self) -> None:
        for name in ("daily-repo-status", "codex-sdk-parity-pass", "codex-sdk-parity-coderabbit-fix"):
            source = (WORKFLOWS / f"{name}.md").read_text()
            self.assertIn("permissions:\n  actions: read\n", source)

    def test_dotnet_agents_prepare_a_sandbox_runtime_directory(self) -> None:
        for name in ("codex-sdk-parity-pass", "codex-sdk-parity-coderabbit-fix"):
            source = (WORKFLOWS / f"{name}.md").read_text()
            compiled = (WORKFLOWS / f"{name}.lock.yml").read_text()
            for text in (source, compiled):
                self.assertIn("XDG_RUNTIME_DIR: /tmp/gh-aw/dotnet-runtime", text)
                self.assertIn("install -d -m 700 /tmp/gh-aw/dotnet-runtime", text)
            self.assertLess(compiled.index("- name: Prepare .NET runtime directory"),
                            compiled.index("- name: Execute Codex CLI"))

    def test_parity_runtime_survives_normal_multi_turn_research(self) -> None:
        source = (WORKFLOWS / "codex-sdk-parity-pass.md").read_text().split("\n---\n", 1)[0]
        compiled = (WORKFLOWS / "codex-sdk-parity-pass.lock.yml").read_text()
        for text in (source, compiled):
            self.assertRegex(text, r'(?m)^env:\n(?:  .*\n)*  GH_AW_CODEX_CONTEXT_REBUILD_CIRCUIT_BREAKER: "false"$')
        self.assertIn("max-ai-credits: 2000", source)
        execution = compiled.split("      - name: Execute Codex CLI\n", 1)[1].split("      - name:", 1)[0]
        self.assertIn("timeout-minutes: 40", execution)
        self.assertNotIn("GH_AW_CODEX_CONTEXT_REBUILD_CIRCUIT_BREAKER:", execution)
        self.assertIn("--env-all", execution)
        self.assertIn('"maxAiCredits":2000', execution)
        self.assertLess(compiled.index("- name: Setup .NET for parity agent"),
                        compiled.index("- name: Execute Codex CLI"))

    def test_scheduled_parity_obeys_persistent_repair_state(self) -> None:
        workflow = (WORKFLOWS / "upstream-sync.yml").read_text()
        parity = workflow.split("\n  parity:\n", 1)[1].split("\n  gate:\n", 1)[0]
        self.assertIn("needs: [sync, resume]", parity)
        self.assertIn("needs.resume.outputs.proceed == 'true'", parity)
        self.assertIn("upstream_sync_gate.py can-resume", workflow)

    def test_nuget_upload_uses_trusted_publishing(self) -> None:
        ci = (WORKFLOWS / "ci.yml").read_text()
        upload = ci.split("\n  NugetUpload:\n", 1)[1].split("\n  GitHubRelease:\n", 1)[0]
        self.assertIn("id-token: write", upload)
        self.assertEqual(1, ci.count("id-token: write"))
        self.assertLess(upload.index("uses: NuGet/login@"), upload.index("dotnet nuget push"))
        self.assertIn("      id: nuget-login\n      uses: NuGet/login@", upload)
        self.assertIn("NUGET_API_KEY: ${{ steps.nuget-login.outputs.NUGET_API_KEY }}", upload)
        pushes = [line for line in upload.splitlines() if "dotnet nuget push" in line]
        self.assertEqual(2, len(pushes))
        for push in pushes:
            self.assertIn('--api-key "$NUGET_API_KEY"', push)
        self.assertNotIn("secrets.", upload)

    def test_sync_release_and_model_contract(self) -> None:
        ci = (WORKFLOWS / "ci.yml").read_text()
        release_job = ci.split("\n  GitHubRelease:\n", 1)[1]
        self.assertIn("needs: [changes, build-and-test, NugetUpload]", release_job)
        self.assertIn("ref: ${{ needs.changes.outputs.checkout_ref }}", release_job)
        self.assertIn("publish_sdk_release.py", release_job)
        sync = (WORKFLOWS / "upstream-sync.yml").read_text()
        self.assertIn("--verify-published", sync)
        for name in ("daily-repo-status", "codex-sdk-parity-pass", "codex-sdk-parity-coderabbit-fix"):
            source = (WORKFLOWS / f"{name}.md").read_text()
            compiled = (WORKFLOWS / f"{name}.lock.yml").read_text()
            self.assertIn("model: gpt-6.1-sol", source)
            self.assertIn("GH_AW_MODEL_AGENT_CODEX: gpt-6.1-sol", compiled)
            self.assertIn("GH_AW_MODEL_DETECTION_CODEX: gpt-6.1-sol", compiled)
            self.assertNotIn('model_reasoning_effort = "high"', compiled)
            self.assertEqual(2, compiled.count('model_reasoning_effort = "medium"'))

    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.output = self.root / "output"

    def run_script(self, script: str, **env: str) -> subprocess.CompletedProcess[str]:
        self.output.write_text("")
        return subprocess.run(
            ["bash", "-c", script], cwd=self.root,
            env={**os.environ, "GITHUB_OUTPUT": str(self.output), **env},
            capture_output=True, text=True,
        )

    def git(self, *args: str) -> str:
        return subprocess.check_output(["git", *args], cwd=self.root, text=True).strip()

    def test_release_target_guard(self) -> None:
        self.git("init", "-q", "-b", "master")
        self.git("-c", "user.name=Test", "-c", "user.email=test@example.org", "commit", "-qm", "first", "--allow-empty")
        merged = self.git("rev-parse", "HEAD")
        self.git("checkout", "-qb", "unmerged")
        self.git("-c", "user.name=Test", "-c", "user.email=test@example.org", "commit", "-qm", "unmerged", "--allow-empty")
        unmerged = self.git("rev-parse", "HEAD")
        self.git("checkout", "-q", "master")
        self.git("-c", "user.name=Test", "-c", "user.email=test@example.org", "commit", "-qm", "advanced", "--allow-empty")
        current = self.git("rev-parse", "HEAD")
        script = step_script("ci.yml", "Validate checkout and release target")
        base = dict(
            GITHUB_SHA=current, GITHUB_EVENT_NAME="workflow_dispatch", GITHUB_REF="refs/heads/master",
            DEFAULT_BRANCH="master", PUBLISH="true", RELEASE_SHA=merged,
        )
        scenarios = [
            ({}, True, merged),
            ({"RELEASE_SHA": current}, True, current),
            ({"PUBLISH": "false", "RELEASE_SHA": ""}, True, current),
            ({"PUBLISH": "false", "RELEASE_SHA": "", "GITHUB_EVENT_NAME": "pull_request"}, True, current),
            ({"PUBLISH": "false"}, False, None),
            ({"GITHUB_REF": "refs/heads/feature"}, False, None),
            ({"GITHUB_EVENT_NAME": "pull_request"}, False, None),
            ({"RELEASE_SHA": ""}, False, None),
            ({"RELEASE_SHA": "HEAD"}, False, None),
            ({"RELEASE_SHA": "0" * 40}, False, None),
            ({"RELEASE_SHA": unmerged}, False, None),
        ]
        for overrides, success, target in scenarios:
            with self.subTest(overrides=overrides):
                result = self.run_script(script, **{**base, **overrides})
                self.assertEqual(success, result.returncode == 0, result.stdout + result.stderr)
                self.assertEqual(f"checkout_ref={target}\n" if success else "", self.output.read_text())

    def test_missing_tag_defers_but_transport_failure_fails(self) -> None:
        stub = self.root / "git"
        stub.write_text('#!/bin/sh\nprintf "%s" "$TAG_RESULT"\nexit "$TAG_EXIT"\n')
        stub.chmod(0o755)
        script = step_script("upstream-sync.yml", "Check upstream tag availability")
        for tag_result, tag_exit, expected in [("", "0", "false"), ("abc refs/tags/rust-v1.2.3", "0", "true"), ("", "128", None)]:
            with self.subTest(tag_exit=tag_exit, tag_result=tag_result):
                result = self.run_script(
                    script, PATH=f"{self.root}:{os.environ['PATH']}", LATEST_CODEX_VERSION="1.2.3",
                    TAG_RESULT=tag_result, TAG_EXIT=tag_exit,
                )
                if expected is None:
                    self.assertNotEqual(0, result.returncode)
                    self.assertEqual("", self.output.read_text())
                else:
                    self.assertEqual(0, result.returncode, result.stderr)
                    self.assertEqual(f"ready={expected}\n", self.output.read_text())

    def test_bootstrap_changes_api_marker_and_leaves_integration_baseline(self) -> None:
        stub = self.root / "git"
        stub.write_text('#!/bin/sh\nexit 0\n')
        stub.chmod(0o755)
        marker = self.root / "UPSTREAM_CODEX_VERSION.json"
        marker.write_text(json.dumps({"api": "1.0.0", "integration": "1.0.0"}))
        script = step_script("upstream-sync.yml", "Update pin + submodule")
        result = self.run_script(script, PATH=f"{self.root}:{os.environ['PATH']}", LATEST_CODEX_VERSION="1.2.3")
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual({"api": "1.2.3", "integration": "1.0.0"}, json.loads(marker.read_text()))
        bootstrap = (WORKFLOWS / "upstream-sync.yml").read_text().split("\n  parity:")[0]
        self.assertLess(bootstrap.index("- name: Regenerate upstream DTOs"), bootstrap.index("- name: Create pull request"))
        self.assertNotIn("Verify user automation token", bootstrap)

    def test_dto_generation_is_deterministic_and_cleans_partial_output_on_failure(self) -> None:
        command_log = self.root / "commands.log"
        dotnet = self.root / "dotnet"
        dotnet.write_text(textwrap.dedent("""\
            #!/bin/sh
            printf 'dotnet %s\\n' "$*" >> "$COMMAND_LOG"
            if [ "${FAIL_GENERATE:-0}" = 1 ] && echo "$*" | grep -q -- ' generate$'; then
              exit 1
            fi
            exit 0
            """))
        dotnet.chmod(0o755)
        git = self.root / "git"
        git.write_text(textwrap.dedent("""\
            #!/bin/sh
            printf 'git %s\\n' "$*" >> "$COMMAND_LOG"
            exit 0
            """))
        git.chmod(0o755)
        script = step_script("upstream-sync.yml", "Regenerate upstream DTOs")
        environment = {
            "PATH": f"{self.root}:{os.environ['PATH']}",
            "COMMAND_LOG": str(command_log),
        }

        success = self.run_script(script, **environment)
        self.assertEqual(0, success.returncode, success.stderr)
        self.assertEqual("ready=true\n", self.output.read_text())
        success_commands = command_log.read_text()
        self.assertIn("dotnet restore src/JKToolKit.CodexSDK.UpstreamGen", success_commands)
        self.assertIn("-- generate", success_commands)
        self.assertIn("-- check", success_commands)
        self.assertNotIn("git restore", success_commands)

        command_log.write_text("")
        failure = self.run_script(script, **environment, FAIL_GENERATE="1")
        self.assertEqual(0, failure.returncode, failure.stderr)
        self.assertEqual("ready=false\n", self.output.read_text())
        failure_commands = command_log.read_text()
        self.assertIn("git restore --source=HEAD --staged --worktree", failure_commands)
        self.assertIn("git clean -fd --", failure_commands)


class ExistingPullTests(unittest.TestCase):
    def test_resume_only_expected_same_repo_branch(self) -> None:
        script = step_script("upstream-sync.yml", "Check for an existing upstream PR", "script")
        valid = {"number": 42, "head": {"ref": "automation/upstream-codex-1.2.3", "repo": {"full_name": "owner/repo"}}}
        cases = [
            ([valid], "true"),
            ([{**valid, "head": {**valid["head"], "repo": {"full_name": "fork/repo"}}}], "false"),
            ([], "false"),
        ]
        for pulls, exists in cases:
            with self.subTest(exists=exists):
                harness = f'''
const outputs = {{}};
const core = {{setOutput: (k, v) => outputs[k] = v, notice: () => {{}}}};
const context = {{repo: {{owner: 'owner', repo: 'repo'}}}};
const github = {{rest: {{pulls: {{list: 'pulls'}}}}, paginate: async () => {json.dumps(pulls)}}};
(async () => {{ {script} }})().then(() => console.log(JSON.stringify(outputs)));
'''
                result = subprocess.run(
                    ["node", "-e", harness], env={**os.environ, "UPSTREAM_VERSION": "1.2.3"},
                    capture_output=True, text=True, check=True,
                )
                outputs = json.loads(result.stdout)
                self.assertEqual(exists, outputs["exists"])


if __name__ == "__main__":
    unittest.main()
