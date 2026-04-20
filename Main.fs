namespace VMS.TPS

open System.Windows.Forms
open VMS.TPS.Common.Model.API

[<assembly: ESAPIScript(IsWriteable = true)>]
do ()

/// Represents ESAPI script entry point 
[<System.Runtime.CompilerServices.CompilerGeneratedAttribute>]
type Script() =

    /// Executes script from ESAPI
    member _.Execute(scriptContext: ScriptContext) =
        match ContextValidation.createAppContext scriptContext with
        | Error contextErrors ->
            contextErrors
            |> List.map ContextError.message
            |> String.concat "\n"
            |> MessageBox.Show
            |> ignore

        | Ok appContext ->
            match Workflow.run appContext with
            | Ok message ->
                MessageBox.Show(message) |> ignore

            | Error workflowError ->
                workflowError
                |> WorkflowError.message
                |> MessageBox.Show
                |> ignore