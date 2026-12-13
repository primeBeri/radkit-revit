---
id: m-0
title: "M01 — Output & Log Viewer"
---

## Description

Floating WPF window combining a user-facing Output pane (commands write to it explicitly via IOutputChannel) and a developer/support Log pane (Serilog tail, filterable by module/severity/command). Establishes the IOutputChannel interface and RadKitCommandBase abstract class in the SDK so module developers get Output and Log pre-wired with zero boilerplate. Launched from the Core ribbon.
