# .NET Framework smoke test

On Windows with the .NET 10 SDK and .NET Framework 4.8.1 installed, run from the repository root in PowerShell.

```powershell
dotnet build tests/NetFrameworkSmoke -c Release
& ./tests/NetFrameworkSmoke/bin/Release/net481/NetFrameworkSmoke.exe "C:\path\to\codex.exe"
```

This standalone project exercises the .NET Standard 2.0 assets. It round-trips an empty Agent Framework session, starts a real app server with a temporary Codex home, checks a Unicode working directory, and verifies that a pre-cancelled request leaves the connection usable. It sends no model prompt.

The .NET Standard agent exposes the two tool name sets as `ISet<string>` because `IReadOnlySet<T>` is unavailable on that target. The .NET 10 API is unchanged.

The smoke executable also checks Turkish-culture regex behavior before first SDK use.
It relaunches itself as a local JSON-RPC fixture to test ordered streaming, dynamic tool
dispatch, cancellation of an active wait, explicit turn interruption, and forced shutdown
of a server with a live child. Only the fixture receives the synthetic prompt.
