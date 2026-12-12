"""Check endpoint redaction for the relocated Codex home."""

import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest


class RedactionTests(unittest.TestCase):
    def test_default_roots_include_relocated_logs(self):
        script = Path(__file__).with_name("redact_codex_endpoint_artifacts.py")
        with tempfile.TemporaryDirectory() as tmp:
            log = Path(tmp) / "gh-aw/codex-home/logs/agent.log"
            log.parent.mkdir(parents=True)
            log.write_text("request https://endpoint.example.invalid/v1/responses")
            subprocess.run(
                [sys.executable, str(script)], check=True, capture_output=True,
                env={**os.environ, "RUNNER_TEMP": tmp,
                     "CODEX_LB_BASE_URL": "https://endpoint.example.invalid/v1"},
            )
            self.assertEqual("request [REDACTED_CODEX_LB]/responses", log.read_text())


if __name__ == "__main__":
    unittest.main()
