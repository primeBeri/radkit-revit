---
id: m-11
title: "M04 — Integration Harness (ricaun.RevitTest)"
---

## Description

A pull-based, developer-run integration test tier using ricaun.RevitTest, runnable via dotnet test against a local Revit 2026 (Viewer mode is sufficient — it allows edits, only blocks save/sync). Covers the Revit-bound framework paths currently verified manually: loader end-to-end, ribbon build, command dispatch, hot-reload.
