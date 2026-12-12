---
description: |
  This workflow creates daily repo status reports. It gathers recent repository
  activity (issues, PRs, discussions, releases, code changes) and generates
  engaging GitHub issues with productivity insights, community highlights,
  and project recommendations.

on:
  schedule: daily
  workflow_dispatch:

permissions:
  actions: read
  contents: read
  issues: read
  pull-requests: read

network: defaults

tools:
  bash: ["*"]
  github:
    mode: gh-proxy
    # If in a public repo, setting `lockdown: false` allows
    # reading issues, pull requests and comments from 3rd-parties
    # If in a private repo this has no particular effect.
    lockdown: false
    min-integrity: none # This workflow is allowed to examine and comment on any issues

safe-outputs:
  mentions: false
  allowed-github-references: []
  create-issue:
    title-prefix: "[repo-status] "
    labels: [report, daily-status]
    close-older-issues: true
# Use .github/scripts/compile_gh_aw.py after editing this workflow. See
# docs/Runbooks/GhAwCustomEndpoint.md for the secret-backed endpoint contract.
engine: codex
model: gpt-6.1-sol
max-ai-credits: 2000

post-steps:
  - name: Stage Codex logs
    if: always()
    run: |
      if [ -d "${RUNNER_TEMP}/gh-aw/codex-home/logs" ]; then
        mkdir -p /tmp/gh-aw/codex-logs
        cp -a "${RUNNER_TEMP}/gh-aw/codex-home/logs/." /tmp/gh-aw/codex-logs/
      fi

  - name: Redact Codex endpoint artifacts
    if: always()
    env:
      CODEX_LB_BASE_URL: ${{ secrets.CODEX_LB_BASE_URL }}
    run: python3 .github/scripts/redact_codex_endpoint_artifacts.py

source: githubnext/agentics/workflows/repo-status.md@1c6668b751c51af8571f01204ceffb19362e0f66
---

# Repo Status

Create an upbeat daily status report for the repo as a GitHub issue.

## What to include

- Recent repository activity (issues, PRs, discussions, releases, code changes)
- Progress tracking, goal reminders and highlights
- Project status and recommendations
- Actionable next steps for maintainers

## Style

- Be positive, encouraging, and helpful 🌟
- Use emojis moderately for engagement
- Keep it concise - adjust length based on actual activity

## Process

1. Gather recent activity from the repository
2. Study the repository, its issues and its pull requests
3. Create a new GitHub issue with your findings and insights
