# F# Practical Architecture Doctrine  
## Light DDD + ROP + Workflow/Main split

This document defines a practical style for building F# applications that are:

- domain-aware
- explicit about failures
- disciplined about effects
- readable under change
- usable in real technical systems without enterprise ceremony

This is **not** full DDD.  
This is **light DDD** combined with:

- Railway Oriented Programming
- functional core / imperative shell
- explicit error modeling
- workflow orchestration
- small modules with named responsibilities

The goal is not abstraction for its own sake.  
The goal is to make technical systems easier to evolve, debug, and reason about.

---

# 1. Core philosophy

## 1.1 The main objective

Write code so that:

- domain meaning is visible in types and signatures
- side effects are obvious
- failures are explicit
- orchestration is easy to read
- infrastructure concerns do not leak everywhere
- text/messages are produced at boundaries, not in the domain

This gives a codebase that is:

- safer to refactor
- easier to test
- more predictable
- less coupled to IO/framework details

---

## 1.2 What this style is not

It is not:

- full enterprise DDD
- repository/factory/aggregate ceremony everywhere
- category theory as architecture
- abstracting every module into interfaces by default
- turning small scripts into frameworks

This style avoids both extremes:

- not “just strings and side effects everywhere”
- not “overdesigned domain theater”

---

## 1.3 The practical target

The target is:

- explicit types where meaning matters
- `Result` for failure-bearing flows
- pure functions by default
- effectful functions clearly marked by signatures
- workflow modules for orchestration
- `Main.fs` as outer shell only

That is enough for many technical codebases.

---

# 2. The architecture shape

Use this mental model:

## 2.1 Domain

Contains meaning.

Examples:

- value objects
- records representing domain concepts
- unions representing outcomes or errors
- pure rules
- validation
- domain services

The domain should answer:

- what does this concept mean?
- what is valid?
- what is an allowed state?
- what business rule applies?

The domain should not answer:

- how to write a file
- how to call HTTP
- how to show a dialog
- how to parse JSON from a specific external shape
- how to talk to a framework UI

---

## 2.2 Infrastructure

Contains effects and integration.

Examples:

- file IO
- HTTP
- database
- JSON/XML/HTML parsing
- process launching
- framework interop
- third-party SDK calls

Infrastructure should be explicit and boring.

Its job is:

- read/write external world
- convert exceptions to typed failures
- provide data in a shape useful to workflow/domain

Infrastructure should not contain business policy unless absolutely forced by the external API.

---

## 2.3 Workflow / Application

Contains orchestration.

This is the layer that says:

- first do this
- then validate that
- then process items
- then collect results
- then render/save/display something
- some failures are fatal
- some failures are per-item and get reported

This layer composes domain and infrastructure.

This is where computation expressions are most useful.

---

## 2.4 Main

Contains outer shell only.

It should do things like:

- start the application
- set up dependencies
- start transaction / begin modifications if framework requires it
- invoke workflow
- handle ultimate boundary concerns if needed

`Main.fs` should not be an orchestration dump.

It should be minimal.

---

# 3. Recommended file structure

A practical default layout:

```fsharp
Domain/
    Types.fs
    Errors.fs
    Rules.fs

Infrastructure/
    Http.fs
    FileSystem.fs
    Serialization.fs

Application/
    Workflow.fs

Main.fs
```

For smaller projects, flatten it:

```fsharp
000_Domain.fs
010_Infrastructure.fs
020_Workflow.fs
030_Main.fs
```

For projects that need a few domain/infrastructure modules:

```fsharp
000_Domain.fs
010_FileStore.fs
011_HttpClient.fs
012_HtmlRenderer.fs
020_Workflow.fs
030_Main.fs
```

The rule is not file count.  
The rule is **clear responsibility**.

---

# 4. Domain modeling in light DDD

## 4.1 Use domain names, not anonymous primitives

Bad:

```fsharp
string * string
```

Good:

```fsharp
type CustomerId = CustomerId of string

type OrderPair =
    { Source : CustomerId
      Target : CustomerId }
```

Why:

- names carry meaning
- signatures become self-documenting
- positional bugs decrease
- refactoring gets safer

Anonymous primitives are fine for trivial local code.
They are weak for boundaries and workflows.

---

## 4.2 Use records when meaning exists

If two or more fields belong together conceptually, use a record.

Bad:

```fsharp
type CustomerInput = string * string * int
```

Good:

```fsharp
type CustomerInput =
    { FirstName : string
      LastName : string
      Age : int }
```

Why:

- construction becomes clearer
- future change becomes easier
- the code reads like the problem space

---

## 4.3 Use single-case unions / value objects where identity matters

Value objects are useful when a primitive has domain meaning.

Example:

```fsharp
type EmailAddress = private EmailAddress of string

module EmailAddress =

    /// Creates email address from raw string
    let create (value: string) =
        if System.String.IsNullOrWhiteSpace value then
            Error "Email address was empty."
        elif value.Contains("@") |> not then
            Error "Email address was invalid."
        else
            Ok (EmailAddress value)

    /// Returns raw email address value
    let value (EmailAddress value) = value
```

Why:

- prevents invalid construction
- centralizes validation
- makes signatures more meaningful

Use value objects selectively.
Do not wrap every integer in the system.

Use them when:

- identity matters
- invariants matter
- confusion risk is real
- the type appears often in important signatures

---

## 4.4 Keep domain functions pure when possible

Example:

```fsharp
type Invoice =
    { Subtotal : decimal
      VatRate : decimal }

/// Calculates invoice total
let calculateTotal (invoice: Invoice) =
    invoice.Subtotal * (1.0m + invoice.VatRate)
```

This is pure:

- same input -> same output
- no IO
- no mutation of external state
- easy to test

Prefer this whenever possible.

---

## 4.5 Domain services are allowed

Not everything has to be a method on a record.
A functional domain service is normal.

Example:

```fsharp
type TransferRequest =
    { FromAccount : AccountId
      ToAccount : AccountId
      Amount : decimal }

type TransferError =
    | SameAccount
    | InvalidAmount

/// Validates transfer request
let validateTransfer (request: TransferRequest) =
    if request.FromAccount = request.ToAccount then
        Error SameAccount
    elif request.Amount <= 0m then
        Error InvalidAmount
    else
        Ok request
```

This is still domain logic even though it is just a module function.

---

# 5. Error modeling

## 5.1 Errors are part of the model

In this style, failure is not hidden.

If something can fail in a meaningful way, the signature should say so:

```fsharp
val parseConfig : string -> Result<Config, ConfigError>
```

This is much better than:

```fsharp
val parseConfig : string -> Config
```

when the function may blow up on malformed input.

---

## 5.2 Use `Result<'a, 'error>` as the default failure model

For most workflows, `Result` is enough.

```fsharp
type ParseError =
    | InvalidFormat of string
    | MissingField of string

/// Parses text into domain data
let parseInput (text: string) : Result<MyData, ParseError> =
    ...
```

Why:

- failure becomes explicit
- composition becomes simple
- callers are forced to handle success/failure shape
- the type is familiar

---

## 5.3 Use string errors only where appropriate

Using `string` everywhere is practical, but it has tradeoffs.

This is acceptable:

- quick scripts
- throwaway glue
- outer display boundaries
- logging text
- very small modules

This is weak for richer systems:

```fsharp
Result<'a, string>
```

because you lose:

- category
- branching power
- structure
- intent

Preferred default:

- typed DU errors in domain/infrastructure modules
- convert to strings at display boundary

Example:

```fsharp
type SaveError =
    | AccessDenied of string
    | DiskFull
    | InvalidPath of string
```

Then later:

```fsharp
module SaveError =

    /// Converts save error to display text
    let message =
        function
        | AccessDenied path -> $"Access denied: {path}"
        | DiskFull -> "Disk is full."
        | InvalidPath path -> $"Invalid path: {path}"
```

---

## 5.4 Avoid meaningless catch-all errors

This is often weak:

```fsharp
type DomainError =
    | InvalidName
    | UnexpectedError of string
```

`UnexpectedError` becomes a junk drawer.

Use it only if it corresponds to a real design choice.
Otherwise keep errors more specific, or let infrastructure boundary own the generic failure.

---

## 5.5 Distinguish error classes by layer

A useful default:

### Domain errors
Business meaning.

```fsharp
type RegistrationError =
    | EmailAlreadyUsed
    | AgeBelowMinimum
    | InvalidCountryCode of string
```

### Infrastructure errors
External/system meaning.

```fsharp
type HttpError =
    | RequestFailed of string
    | Timeout
    | InvalidJson of string
```

### Workflow/application errors
Fatal use-case failures.

```fsharp
type WorkflowError =
    | RegistrationFailed of RegistrationError
    | NotificationFailed of HttpError
    | ReportWriteFailed of FileError
```

This layered structure is practical and readable.

---

# 6. Railway Oriented Programming in this style

## 6.1 What ROP is here

ROP is not a religion or a diagram.
In this context it means:

- success path is explicit
- failure path is explicit
- composition happens without nested branching everywhere
- error flow is controlled by types

Example:

```fsharp
open FsToolkit.ErrorHandling

let workflow input =
    result {
        let! validated = validate input
        let! transformed = transform validated
        let! saved = save transformed
        return saved
    }
```

This is the main use.

---

## 6.2 Where ROP is strongest

ROP is most useful when:

- steps are sequential
- any step may fail
- short-circuiting is correct
- errors matter

Examples:

- parsing then validating then saving
- loading config then authenticating then calling service
- reading file then parsing then mapping then persisting

---

## 6.3 Where ROP is not the only model

Not every flow should short-circuit globally.

In batch/report workflows, often the rule is:

- global setup failures are fatal
- per-item failures should be preserved and reported

In those cases, use `Result` per item, not one giant `Result` for all items.

Example:

```fsharp
type RowResult<'input,'success,'error> =
    { Input : 'input
      Result : Result<'success,'error> }
```

Then:

```fsharp
let processBatch items =
    items
    |> List.map (fun item ->
        { Input = item
          Result = processItem item })
```

This is still ROP-informed, but not naive global short-circuiting.

---

## 6.4 ROP edges

A key technique:

**Convert uncertainty to `Result` at the edge.**

Edges are places where the world can fail unpredictably:

- IO
- HTTP
- DB
- parsing
- SDK interop
- process start
- framework mutation
- user input

At these edges:

- exceptions happen
- nulls appear
- schemas drift
- permissions fail

The rule:

> Catch and convert at the edge, then compose inward as `Result`.

Example:

```fsharp
type FileError =
    | NotFound of string
    | ReadFailed of string

/// Reads file contents
let readFile path : Result<string, FileError> =
    try
        System.IO.File.ReadAllText path |> Ok
    with
    | :? System.IO.FileNotFoundException ->
        Error (NotFound path)
    | ex ->
        Error (ReadFailed ex.Message)
```

This is one of the most important practices in this style.

---

## 6.5 Use computation expressions for orchestration, not for hiding chaos

Good:

```fsharp
let createUser input =
    result {
        let! email = EmailAddress.create input.Email
        let! user = buildUser email input
        do! saveUser user
        return user
    }
```

Bad:

- 150-line computation expression
- business logic hidden in lambdas
- formatting, logging, rules, IO, and mutation all inline

The CE should read like a use-case script.

---

# 7. Pure / fallible / effectful distinction

A very important design technique is separating these kinds of functions.

## 7.1 Pure total

Cannot fail meaningfully.

```fsharp
/// Calculates annual salary
let annualize monthlySalary =
    monthlySalary * 12m
```

Type:

```fsharp
decimal -> decimal
```

---

## 7.2 Pure fallible

No side effects, but may reject input.

```fsharp
/// Parses positive integer
let parsePositiveInt (text: string) : Result<int, string> =
    match System.Int32.TryParse text with
    | true, value when value > 0 -> Ok value
    | _ -> Error "Value must be a positive integer."
```

Type:

```fsharp
string -> Result<int, string>
```

---

## 7.3 Effectful fallible

Touches the world and may fail.

```fsharp
/// Reads text file
let readFile (path: string) : Result<string, FileError> =
    ...
```

Type:

```fsharp
string -> Result<string, FileError>
```

or maybe:

```fsharp
string -> Async<Result<string, FileError>>
```

This distinction sharpens design.
Not every failing function is “effectful”.
Not every effectful function is large.

---

# 8. Functional core / imperative shell

This is closely aligned with the style.

## 8.1 Functional core

Contains:

- domain types
- pure rules
- validators
- transformers
- domain calculations
- domain outcomes/errors

These are deterministic and easy to test.

---

## 8.2 Imperative shell

Contains:

- starting the program
- loading files
- calling external systems
- showing UI
- mutating external framework state
- transaction boundaries
- invoking workflow

In this style:

- `Main.fs` is part of the shell
- infrastructure modules are shell-side
- workflow sits between shell and domain

---

# 9. Workflow module doctrine

This is important enough to state explicitly.

## 9.1 Always prefer a `Workflow` file/module for orchestration

The workflow module owns:

- sequencing
- fatal vs recoverable distinction
- calling infrastructure
- calling domain functions
- collecting outputs
- returning application-level results

It should not own framework bootstrapping.
That belongs in `Main.fs`.

---

## 9.2 What belongs in workflow

Examples:

- fetch data
- validate
- process items
- collect row results
- render report
- send notification
- decide whether one item failure stops everything or not

Example:

```fsharp
module Workflow =

    open FsToolkit.ErrorHandling

    type WorkflowError =
        | LoadError of FileError
        | SaveError of SaveError

    /// Runs the use case
    let run load save input =
        result {
            let! raw = load input |> Result.mapError LoadError
            let processed = raw |> List.map processItem
            do! save processed |> Result.mapError SaveError
            return processed
        }
```

---

## 9.3 What should not belong in workflow

Avoid these inside workflow unless they are tiny and unavoidable:

- long raw parsing logic
- low-level HTTP code
- detailed HTML building
- framework-specific entrypoint concerns
- UI popups
- direct environment access all over the place

Move those to infrastructure or main.

---

## 9.4 Workflow errors are usually fatal use-case failures

A useful design distinction:

### Fatal workflow failures
Examples:
- cannot load source data
- cannot authenticate
- cannot save report
- cannot open required resource

### Per-item failures
Examples:
- one row invalid
- one transformation rejected
- one entity missing
- one API call for one item failed but batch continues

Workflow should model this intentionally.

---

# 10. Main.fs doctrine

## 10.1 Main is the outer shell

`Main.fs` should contain:

- app startup
- dependency construction
- framework-required boilerplate
- transaction start if needed
- call into workflow

Example:

```fsharp
module Main

open Application.Workflow

[<EntryPoint>]
let main _ =
    let dependencies =
        { Load = FileStore.load
          Save = FileStore.save }

    Workflow.run dependencies
    |> ignore

    0
```

---

## 10.2 Keep API/framework specifics in Main or thin gateway modules

If a framework requires:

- a special entry class
- transaction start
- service registration
- host builder
- mutation permission
- CLI argument parsing

that belongs in `Main.fs` or a thin boundary module.

Do not contaminate domain logic with it.

---

# 11. Returning data, not messages

One of the most useful rules.

## 11.1 Domain success should return structured data

Bad:

```fsharp
Result<string, Error>
```

when the string is just:
- `"Success"`
- `"Copied successfully"`
- `"Done"`

Better:

```fsharp
type CopyOutcome =
    { ItemsCopied : int
      SourceRemoved : bool }

Result<CopyOutcome, CopyError>
```

Why:

- structured data can be reused
- formatting is deferred
- UI/report/logging can each render differently
- you avoid coupling domain to presentation

---

## 11.2 Create messages at the boundary

Example:

```fsharp
module CopyOutcome =

    /// Converts copy outcome to display text
    let message outcome =
        if outcome.SourceRemoved then
            $"Copied {outcome.ItemsCopied} items and removed source."
        else
            $"Copied {outcome.ItemsCopied} items."
```

This belongs in display/reporting boundary, not in core domain behavior.

---

# 12. Batch and reporting patterns

Technical systems often process collections and generate outputs.  
This requires slightly different thinking than one-step ROP.

## 12.1 Preserve input with result

This is a strong pattern:

```fsharp
type ItemResult<'input,'success,'error> =
    { Input : 'input
      Result : Result<'success,'error> }
```

Then:

```fsharp
/// Processes all inputs while preserving individual outcomes
let processAll inputs =
    inputs
    |> List.map (fun input ->
        { Input = input
          Result = processOne input })
```

Why:

- failures remain attached to original input
- reporting becomes easy
- partial success is first-class
- the whole run need not fail because one item failed

This is excellent for:
- data imports
- plan checks
- report generation
- structure/plan mapping
- QA tools
- migrations

---

## 12.2 Distinguish summary result from item result

Example:

```fsharp
type ItemResult<'input,'success,'error> =
    { Input : 'input
      Result : Result<'success,'error> }

type BatchSummary<'input,'success,'error> =
    { Items : ItemResult<'input,'success,'error> list
      SuccessCount : int
      FailureCount : int }
```

This lets workflow return a full picture.

---

# 13. Message formatting and boundary modules

## 13.1 Each error type should ideally have a message function

Example:

```fsharp
module RegistrationError =

    /// Converts registration error to display text
    let message =
        function
        | EmailAlreadyUsed -> "Email address is already used."
        | AgeBelowMinimum -> "Minimum age requirement was not met."
        | InvalidCountryCode code -> $"Invalid country code: {code}"
```

Why:

- one place for human-readable text
- avoids random string formatting scattered around
- easier to localize or revise later

---

## 13.2 Display code should consume domain/outcome types

Example:

```fsharp
type ReportRow =
    { CustomerId : string
      Message : string }

/// Creates report row from item result
let toReportRow item =
    let message =
        match item.Result with
        | Ok success -> Success.message success
        | Error error -> DomainError.message error

    { CustomerId = item.Input.CustomerId
      Message = message }
```

Boundary modules do the final rendering.

---

# 14. Dependency style

## 14.1 Do not abstract everything behind interfaces by default

For many F# codebases, explicit functions or records of functions are enough.

Example:

```fsharp
type Dependencies =
    { LoadCustomers : unit -> Result<Customer list, LoadError>
      SaveReport : Report -> Result<unit, SaveError> }
```

This is often simpler than OO interfaces.

---

## 14.2 Inject what the workflow needs, not the whole world

Bad:

```fsharp
let run everything context = ...
```

Better:

```fsharp
type Dependencies =
    { Load : Input -> Result<Data, LoadError>
      Save : Output -> Result<unit, SaveError> }

let run deps input = ...
```

This keeps workflow focused.

---

# 15. Module design rules

## 15.1 Each module should have a single responsibility

Examples:

- `EmailAddress` module: creation/value/validation
- `JsonConfigLoader` module: JSON config loading
- `Workflow` module: orchestration
- `HtmlRenderer` module: rendering HTML
- `FileStore` module: file read/write

Avoid “god modules” containing:
- parsing
- validation
- IO
- orchestration
- formatting
- startup
- domain types

all together.

---

## 15.2 Functions should be small and named by intent

Prefer:

```fsharp
let validateCustomer
let mapToDomain
let saveReport
let buildSummary
```

Over:

```fsharp
let process
let handle
let doStuff
let run2
```

Good names are part of architecture.

---

# 16. What to keep pure, what to isolate

## Keep pure:
- validation
- normalization
- conversions
- comparisons
- calculations
- policy rules
- summary computations
- domain construction where possible

## Isolate:
- file read/write
- http calls
- process start
- db transactions
- environment variables
- system clock if significant
- random generation
- framework mutation

This separation is the main maintainability gain.

---

# 17. Practical code examples

## 17.1 Value object + validator

```fsharp
type ProductCode = private ProductCode of string

module ProductCode =

    /// Creates product code from raw text
    let create (value: string) =
        if System.String.IsNullOrWhiteSpace value then
            Error "Product code was empty."
        elif value.Length < 3 then
            Error "Product code was too short."
        else
            Ok (ProductCode (value.Trim().ToUpperInvariant()))

    /// Returns raw product code value
    let value (ProductCode value) = value
```

---

## 17.2 Domain record instead of tuple

```fsharp
type PriceChange =
    { Product : ProductCode
      OldPrice : decimal
      NewPrice : decimal }
```

---

## 17.3 Typed domain error

```fsharp
type PriceChangeError =
    | NegativePrice
    | SamePrice
    | ExcessiveIncrease of decimal
```

---

## 17.4 Pure fallible domain rule

```fsharp
/// Validates price change rules
let validatePriceChange change =
    if change.NewPrice < 0m then
        Error NegativePrice
    elif change.NewPrice = change.OldPrice then
        Error SamePrice
    elif change.NewPrice > change.OldPrice * 10m then
        Error (ExcessiveIncrease change.NewPrice)
    else
        Ok change
```

---

## 17.5 Infrastructure edge

```fsharp
type FileError =
    | FileNotFound of string
    | FileReadFailed of string

/// Reads file safely
let readFile path =
    try
        System.IO.File.ReadAllText path |> Ok
    with
    | :? System.IO.FileNotFoundException ->
        Error (FileNotFound path)
    | ex ->
        Error (FileReadFailed ex.Message)
```

---

## 17.6 Workflow orchestration

```fsharp
open FsToolkit.ErrorHandling

type WorkflowError =
    | LoadError of FileError
    | ValidationError of PriceChangeError

/// Runs price change workflow
let run read path rawChange =
    result {
        let! _ = read path |> Result.mapError LoadError
        let! validChange = validatePriceChange rawChange |> Result.mapError ValidationError
        return validChange
    }
```

---

## 17.7 Batch/report pattern

```fsharp
type ItemResult<'input,'success,'error> =
    { Input : 'input
      Result : Result<'success,'error> }

/// Processes all items individually
let processAll items =
    items
    |> List.map (fun item ->
        { Input = item
          Result = validatePriceChange item })
```

---

## 17.8 Message formatting at boundary

```fsharp
module PriceChangeError =

    /// Converts price change error to display text
    let message =
        function
        | NegativePrice -> "New price cannot be negative."
        | SamePrice -> "New price must differ from old price."
        | ExcessiveIncrease value -> $"New price {value} is too high."

/// Builds display message from item result
let toMessage item =
    match item.Result with
    | Ok _ -> "Valid"
    | Error error -> PriceChangeError.message error
```

---

# 18. Default project doctrine for future chats

Use this as the default assumption unless there is a good reason not to.

## 18.1 Structural doctrine

- `Domain` holds types/rules/errors
- `Infrastructure` holds effects/integration
- `Workflow` orchestrates use cases
- `Main` is shell/startup only

## 18.2 Type doctrine

- prefer records over tuples when meaning exists
- use value objects where identity/invariants matter
- do not wrap every primitive unnecessarily
- return domain data, not success prose

## 18.3 Error doctrine

- `Result` is the default failure channel
- typed errors inside modules
- string conversion at boundary
- avoid generic junk-drawer cases unless needed

## 18.4 ROP doctrine

- use `result {}` for sequential orchestration
- short-circuit for fatal workflow failures
- preserve per-item results in batch/report flows
- convert exceptions at edges

## 18.5 Purity doctrine

- pure by default
- fallible pure functions separate from effectful ones
- isolate mutation/IO/framework interop

## 18.6 File doctrine

Always prefer having:

- `Workflow.fs`
- `Main.fs`

even in small projects, unless the whole project is truly trivial.

That split alone improves clarity.

---

# 19. What to avoid

Avoid these patterns as defaults:

## 19.1 Strings everywhere

```fsharp
Result<'a, string>
```

for every module forever.

It is useful sometimes, but weak as a global architecture.

---

## 19.2 Raw tuples at boundaries

```fsharp
(string * string * bool)
```

where the fields represent real concepts.

---

## 19.3 Domain returning UI text

```fsharp
Result<string, DomainError>
```

when the string is really just a message.

---

## 19.4 Giant workflow modules

A workflow module should orchestrate, not become the entire application.

---

## 19.5 Scattered `try/with`

Catch where unsafe things happen, not randomly in the middle of pure logic.

---

## 19.6 Full DDD ceremony without need

Do not create:
- repositories
- aggregates
- factories
- service abstractions
- domain events

unless the real complexity justifies them.

---

# 20. Final condensed doctrine

This is the shortest version worth remembering.

## The mental model

- Raw outside, typed inside.
- Name concepts explicitly.
- Effects live at edges.
- `Result` carries failure explicitly.
- Workflow orchestrates.
- Main starts and wires.
- Domain returns data, not prose.
- Errors stay typed until display boundary.
- Batch workflows preserve per-item outcomes.
- Use enough DDD to improve clarity, not enough to create ceremony.

## The practical implementation model

- `Workflow.fs` for orchestration
- `Main.fs` for framework/API/startup shell
- domain modules for rules and types
- infrastructure modules for IO and integration
- `FsToolkit.ErrorHandling` for workflow composition
- records over tuples
- value objects when identity matters
- typed errors where branching matters
- string conversion only at the edges

---

This should be treated as the default style guide for future discussions and rewrites.
