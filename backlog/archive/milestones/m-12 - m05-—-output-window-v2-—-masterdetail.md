---
id: m-12
title: "M05 — Output Window v2 — Master/Detail"
---

## Description

Redesign the Output tab as master/detail: a left command-history list (Last command / All / individual) and the existing output pane on the right, backed by a Revit-free OutputHistory ring buffer (config size, default 20, hard cap 1000). Focused-by-default, with history to inspect. Absorbs the OutputWindow God-object decomposition (OutputPane extraction) and the unbounded-output-buffer fix from the architecture review.
