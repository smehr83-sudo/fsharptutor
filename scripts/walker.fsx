//run with: dotnet fsi walker.fsx

//testing values using reflection to check if format is matched with existing json files

open System
open System.Collections.Generic
open System.Text.Json
open FSharp.Reflection

let describe (code: string) (variables: (string * obj) list) : string = 
    let ids = Dictionary<obj, string>(HashIdentity.Reference) //remembers which heap object we gave an ID to already
    let heap = List<int *string>()

    let nilSlot = """{ "nil": true }"""

    //recursively parsing one value into a slot like { "int": 5 }
    let rec slotOf (value: obj) : string =
        match value with
        | null -> nilSlot
        | :? int as n ->sprintf """{ "int": %d }"""n
        | _ -> //wildcard which will be used for anything other than list, tuple, reference, variable
            let t = value.GetType()
            if t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<list<_>> then
                let case, fields = FSharpValue.GetUnionFields(value, t)
                if case.Name = "Empty" then nilSlot
                else pointerTo value "listnode" fields
            elif FSharpType.IsTuple t then
                pointerTo value "tuple" (FSharpValue.GetTupleFields value)
            elif t.IsGenericType && t.GetGenericTypeDefinition() = typedefof<Ref<_>> then
                pointerTo value "ref" (FSharpValue.GetRecordFields value)
            else
                sprintf """{ "other": %s}""" (JsonSerializer.Serialize(value.ToString()))

    and pointerTo (value: obj) (kind:string) (children: obj[]) : string =
        match ids.TryGetValue value with
        | true, id -> sprintf """{ "ptr": "%s" }"""id //already have id, use that
        | _ ->
                let number = ids.Count + 1
                let id = sprintf "h%d" number
                ids.[value] <- id   // register BEFORE visiting children
                let slots = children |> Array.map slotOf |> String.concat ", "
                heap.Add((number, sprintf """{ "id": "%s", "kind": "%s", "slots": [ %s ] }""" id kind slots))
                sprintf """{ "ptr": "%s" }""" id

    let stackJson =
        variables
        |> List.map (fun (name, v) -> sprintf """{"name": "%s", "slot":%s }""" name (slotOf v))
        |> String.concat ",\n"

    let heapJson = 
        heap
        |> Seq.sortBy fst
        |> Seq.map snd
        |> String.concat ",\n"

    let raw = 
        sprintf """{ "code": %s, "stack": [ %s ], "heap": [ %s ] }"""
            (JsonSerializer.Serialize code) stackJson heapJson

    // Re-print with indentation so it's easy to read
    let options = JsonSerializerOptions(WriteIndented = true)
    JsonSerializer.Serialize(JsonDocument.Parse(raw).RootElement, options)

// ------------------------------------------------------------
// Example 4: refs
// ------------------------------------------------------------
let example4 () =
    let x = ref 42
    let y = ref 42
    let z = x
    describe
        "let x = ref 42\nlet y = ref 42\nlet z = x"
        [ "x", box x; "y", box y; "z", box z ]

// ------------------------------------------------------------
// Example 1: lists
// ------------------------------------------------------------
let example1 () =
    let x = 17
    let L1 = [1; 2; 3; 4]
    let hd = List.head L1
    let tl = List.tail L1
    let L2 = L1 @ [5]
    let L3 = 0 :: L1
    describe
        "let x = 17\nlet L1 = [1; 2; 3; 4]\nlet hd = List.head L1\nlet tl = List.tail L1\nlet L2 = L1 @ [5]\nlet L3 = 0 :: L1"
        [ "x", box x; "L1", box L1; "hd", box hd; "tl", box tl; "L2", box L2; "L3", box L3 ]

let example3 () =
    let LT = [(1,2); (3,4)]
    describe
        "let LT = [(1, 2); (3, 4)]"
        [ "LT", box LT ]

let example5 () =
    let x = ref 10
    let myrefs = [x; x; ref 40]
    describe
        "let x = ref 10\nlet myrefs = [x; x; ref 40]"
        [ "x", box x; "myrefs", box myrefs ]

printfn "=== Example 4 ==="
printfn "%s" (example4 ())
printfn ""
printfn "=== Example 1 ==="
printfn "%s" (example1 ())
printfn ""
printfn "=== Example 3 ==="
printfn "%s" (example3 ())
printfn "=== Example 5 ==="
printfn "%s" (example5 ())
printfn ""
