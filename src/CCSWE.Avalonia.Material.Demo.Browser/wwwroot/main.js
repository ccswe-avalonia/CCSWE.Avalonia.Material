import { dotnet } from './_framework/dotnet.js'

const dotnetRuntime = await dotnet
    .withDiagnosticTracing(false)
    .withApplicationArgumentsFromQuery()
    .create();

// No arguments here: they would replace the query string's (?arg=--page&arg=3).
await dotnetRuntime.runMain();
