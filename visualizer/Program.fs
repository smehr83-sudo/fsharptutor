open System.IO
open FSharp.Compiler.Interactive.Shell

let input = new StringReader("")
let output = new StringWriter()
let errors = new StringWriter()

let config = FsiEvaluationSession.GetDefaultConfiguration()
let args = [| "fsi"; "--noninteractive" |]

let session = FsiEvaluationSession.Create(config, args, input, output, errors)

let commandLine = System.Environment.GetCommandLineArgs()
let code = File.ReadAllText commandLine.[1]


let result, diagnostics = session.EvalInteractionNonThrowing(code)

match result with
| Choice1Of2 _ ->
    let variables =
        [ for bound in session.GetBoundValues() do
            if bound.Name <> "it" then
                yield bound.Name, bound.Value.ReflectionValue ]
    let json = Walker.describe code variables
    File.WriteAllText("output.json", json)
    printfn "Saved output.json"
| Choice2Of2 ex ->
    printfn "%s" ex.Message
    for d in diagnostics do
        printfn "Line %d: %s" d.StartLine d.Message