namespace VMS.TPS

(*
--------------------------------------------------------------------------------
ContextValidation.fs

This module is the ESAPI boundary gate.

It exists to separate raw framework state from trusted application state.

The ESAPI entrypoint gives us ScriptContext. That object is useful, but it is
not yet application-ready. It may be missing patient, course, plan setup, or
structure set. If workflow code starts directly from ScriptContext, the workflow
usually becomes noisy, nested, and defensive. That makes the actual use case
harder to read because the real work gets mixed with startup checks.

The purpose of this module is to stop that from happening.

The rule is simple:

- Main.fs receives ScriptContext from ESAPI
- ContextValidation validates ScriptContext
- ContextValidation builds AppContext
- Workflow.fs runs only on AppContext

So the mental model is:

- ScriptContext is raw framework input
- AppContext is validated application input

This gives us a cleaner boundary.

Why this shape is useful:

- Workflow code stays flat
- Null / existence checks live in one place
- Maintainers can immediately see what is guaranteed
- Scripts across the codebase can share the same startup pattern
- The application reads in domain/application terms instead of framework terms

AppContext should contain only what the workflow actually needs. It should not
become a dump of everything available from ESAPI. The point is not to mirror
the framework object graph. The point is to define the minimum trusted state
required to start the use case.

Validation style:

- Independent startup checks can be accumulated with validation {}
- Dependent checks can continue afterward once the required value exists
- This lets us report several startup problems together instead of failing on
  the first one only

Naming style:

- Use explicit names such as scriptContext, planSetup, structureSet, appContext
- Avoid compressed names like ctx, ps, ss in boundary code
- The boundary is already cognitively heavy, so readability matters more than
  brevity

Responsibility boundary:

- This module validates presence and minimum readiness
- This module does not perform workflow logic
- This module does not write files, build reports, or perform business actions
- This module only turns raw ESAPI state into trusted application state

In short:

- validate once
- build AppContext once
- let the rest of the script operate on trusted data
- do not let workflow start from raw ScriptContext

--------------------------------------------------------------------------------
*)

open FsToolkit.ErrorHandling
open VMS.TPS.Common.Model.API

/// Represents validated application context for ESAPI workflows
type AppContext =
    { Patient : Patient
      Course : Course
      PlanSetup : PlanSetup
      StructureSet : StructureSet }

/// Represents ESAPI context validation error
type ContextError =
    | MissingPatient
    | MissingCourse
    | MissingPlanSetup
    | MissingStructureSet
    | EmptyStructureSet

module ContextError =

    /// Converts context validation error to display text
    let message =
        function
        | MissingPatient -> "No patient in script context."
        | MissingCourse -> "No course in script context."
        | MissingPlanSetup -> "No plan setup in script context."
        | MissingStructureSet -> "No structure set in script context."
        | EmptyStructureSet -> "Structure set contains no structures."

module ContextValidation =

    /// Requires object to be non-null
    let requireNotNull error value =
        if obj.ReferenceEquals(value, null) then
            Error [ error ]
        else
            Ok value

    /// Requires predicate to hold for value
    let requireThat predicate error value =
        if predicate value then
            Ok value
        else
            Error [ error ]

    /// Validates patient from script context
    let validatePatient (scriptContext: ScriptContext) =
        scriptContext.Patient
        |> requireNotNull MissingPatient

    /// Validates course from script context
    let validateCourse (scriptContext: ScriptContext) =
        scriptContext.Course
        |> requireNotNull MissingCourse

    /// Validates plan setup from script context
    let validatePlanSetup (scriptContext: ScriptContext) =
        scriptContext.PlanSetup
        |> requireNotNull MissingPlanSetup

    /// Validates structure set from plan setup
    let validateStructureSet (planSetup: PlanSetup) =
        result {
            let! structureSet =
                planSetup.StructureSet
                |> requireNotNull MissingStructureSet

            do!
                structureSet
                |> requireThat
                    (fun currentStructureSet -> currentStructureSet.Structures |> Seq.isEmpty |> not)
                    EmptyStructureSet

            return structureSet
        }

    /// Creates validated application context from script context
    let createAppContext (scriptContext: ScriptContext) : Result<AppContext, ContextError list> =
        validation {
            let! patient = validatePatient scriptContext
            and! course = validateCourse scriptContext
            and! planSetup = validatePlanSetup scriptContext

            let! structureSet = validateStructureSet planSetup

            return
                { Patient = patient
                  Course = course
                  PlanSetup = planSetup
                  StructureSet = structureSet }
        }