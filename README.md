# [PersistentState] written by a form post before the circuit connects is lost on Blazor Server

Repro for a dotnet/aspnetcore issue: on a prerendered InteractiveServer page, an enhanced form post made before the circuit connects writes a `[PersistentState]` value that the circuit then renders without. The same post on an InteractiveWebAssembly page keeps the value.

The first commit is the unmodified `dotnet new blazor -int Auto --no-https -n Repro` output. The second commit adds `Repro.Client/Pages/StateForm.razor`, the `/server` and `/wasm` pages, two nav links, a 10 second hold in `Repro/Program.cs` on the request each runtime needs to start, and this README.

## Run

```
cd Repro
dotnet run
```

Open http://localhost:5271/server. The page shows `Renderer: Static, interactive: False` and `Value: (none)` above one enhanced `EditForm` whose only button sets the component's `[PersistentState] string? Value` property. `Program.cs` holds `/_blazor/negotiate` for 10 seconds so the form can be posted before the circuit connects.

## Steps

1. Press Set value within 10 seconds of the page loading. The enhanced POST completes and the page shows `Value: set by post at <time>`, still `Renderer: Static`.
2. Wait for the hold to end. The first line changes to `Renderer: Server, interactive: True` and the value line changes back to `Value: (none)`.
3. Open http://localhost:5271/wasm and repeat. `Program.cs` holds the WebAssembly native runtime file the same way. After the first line changes to `Renderer: WebAssembly, interactive: True`, the value line still shows the posted value.

The server console shows the order for step 2: `StateForm handler ran: value=set by post at <time>`, then `StateForm initialized: renderer=Server interactive=True value=(none)`.

## Expected

The circuit's first render restores the value the post wrote, as the WebAssembly runtime does, so the page keeps `Value: set by post at <time>` when it turns interactive.

## Cause

When Blazor boots, `blazor.web.js` reads the Server persisted-state comment out of the document, removes it, and keeps the value for the circuit. The enhanced POST writes a new comment, but the refresh that runs when the navigation completes only looks for new state on components that already have a renderer, and the Server renderer attaches only once the circuit is connected, so the new comment is never read. When the circuit connects, the first `UpdateRootComponents` message sends the value read at boot, and the server restores the component from it. The unread comment stays in the document after the page turns interactive, which the DOM inspector shows. The WebAssembly runtime reads the document's persisted state when it starts, after the POST, so it sees the new value.
