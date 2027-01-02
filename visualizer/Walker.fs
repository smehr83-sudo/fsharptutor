module Walker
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
