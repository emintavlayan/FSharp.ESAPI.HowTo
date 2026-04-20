namespace VMS.TPS

open FsToolkit.ErrorHandling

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