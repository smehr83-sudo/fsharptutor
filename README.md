# fsharptutor
An instructional tool that produces a diagram for f sharp programs to teach users how lists, tuples, references, and (immutable) variables are stored in memory as reference or value types on the stack and heap. To illustrate, here is [example 5](<design/example 5 online.png>).

**To run**&nbsp;
run dotnet fsi scripts/walker.fsx to print the JSON, open web/index.html in your browser of choice, and choose a JSON file from examples/

I was inspired by pytutor which currently (12.20.2026) does not have a visualizer for f sharp. Note, unlike pytutor, fsharptutor produces the final resultant diagram instead of running step by step as most structures in f sharp are immutable.

Coming soon...run typed in F# code

