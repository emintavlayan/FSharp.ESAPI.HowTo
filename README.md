# F# ESAPI Script Skeleton

Small reference repo for a clean ESAPI script startup pattern in F#.

## Purpose

This repo shows a simple boundary-first structure for ESAPI scripts:

- `Main.fs` receives `ScriptContext`
- `ContextValidation.fs` validates raw ESAPI state
- `AppContext` is created from validated state
- `Workflow.fs` runs only on trusted application data

## Core idea

Do not let workflow start from raw `ScriptContext`.

Use this pipeline instead: `ScriptContext -> ContextValidation -> AppContext -> Workflow`

This keeps:

- startup checks in one place
- workflow code flat and readable
- framework concerns at the boundary
- application code working on validated data

## Files

- `ContextValidation.fs`  
  ESAPI boundary gate. Validates required objects and builds `AppContext`.

- `Workflow.fs`  
  Example application flow running on validated context only.

- `Main.fs`  
  ESAPI entrypoint and shell coordination.

- doctrine markdown file  
  Notes on the reasoning and style behind this structure.

## Why this exists

ESAPI scripts often become noisy because null/existence checks get mixed into workflow logic.  
This repo keeps those checks at the boundary and gives a repeatable startup shape for future scripts.

## Style

This repo follows a practical F# style based on:

- light DDD
- explicit `Result`-based failures
- `FsToolkit.ErrorHandling`
- workflow/main split
- readable, explicit naming

## Intended use

Use this repo as:

- a starter skeleton for new ESAPI scripts
- a reference for boundary validation style
- a companion to the broader F# doctrine notes 
