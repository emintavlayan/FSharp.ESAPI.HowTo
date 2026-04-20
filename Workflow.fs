namespace VMS.TPS

open FsToolkit.ErrorHandling

(*

Workflow.fs

This module is the application orchestration layer.

Its job is to coordinate previously validated application state with the domain
and infrastructure modules that perform the actual work. It sits after
ContextValidation and before the outer ESAPI shell concerns in Main.fs.

The important rule is that this module does not start from raw ScriptContext.
By the time execution reaches this module, ScriptContext has already been
validated and converted into AppContext. That means workflow code can focus on
the use case itself instead of repeating startup checks such as whether patient,
course, plan setup, or structure set exist.

This module should contain orchestration logic such as:

calling domain functions
calling infrastructure functions
sequencing operations
deciding which failures stop the workflow
collecting outputs for later reporting or display

This module should not contain:

raw ESAPI boundary validation
framework entrypoint code
low-level UI shell concerns from Main.fs

The run function is the application entrypoint for the use case itself. It
accepts AppContext, which represents trusted validated input, and then executes
the workflow from there. In other words, run is where the actual script
behavior begins after boundary validation has already succeeded.

So the full script shape is:

Main.fs receives ScriptContext
ContextValidation.fs builds AppContext
Workflow.fs runs the use case on AppContext

This keeps orchestration readable and keeps the distinction between framework
state and application state explicit.

*)

/// Represents workflow error
type WorkflowError =
    | WorkflowFailure of string

module WorkflowError =

    /// Converts workflow error to display text
    let message =
        function
        | WorkflowFailure message -> message

module Workflow =

    /// Runs workflow using validated application context
    let run (appContext: AppContext) : Result<string, WorkflowError> =
        result {
            return $"Plan id: {appContext.PlanSetup.Id}"
        }