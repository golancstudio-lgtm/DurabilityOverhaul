# DnSpy MCP Setup for Bannerlord DLL Exploration

Use the [DnSpy MCP Server Extension](https://github.com/AgentSmithers/DnSpy-MCPserver-Extension) with your existing dnSpy to explore Mount & Blade II: Bannerlord assemblies from Cursor via MCP.

## Known bug: extension crashes when SSE/bridge connects (fixed in PR)

The **official v1.1 release** uses `System.Web.Script.Serialization.JavaScriptSerializer` for JSON. When an SSE client (e.g. Cursor or a bridge) connects, the extension can crash with:

- `System.IO.FileNotFoundException` for `System.Web.Extensions`
- `System.TypeLoadException` for `System.Web.SecurityUtils` (from `System.Web`)

This is [**Issue #15**](https://github.com/AgentSmithers/DnSpy-MCPserver-Extension/issues/15): “Extension crashing using SSE Bridges”. The fix is [**PR #16**](https://github.com/AgentSmithers/DnSpy-MCPserver-Extension/pull/16) (Refactor JSON serialization): the extension is switched from `JavaScriptSerializer` to `System.Text.Json`, so it no longer depends on `System.Web`/`System.Web.Extensions`. **PR #16 is still open** and not in the official release.

**Options:**

1. **Use the fixed extension** – Build the extension from the fork that contains the fix (see [Build extension from fix branch](#build-extension-from-fix-branch-pr-16) below).
2. **Wait** – Use the repo’s release after PR #16 is merged and a new version is published.

## What’s already done

- **Extension** is at: `E:\DnSpy-MCP-Extension` (downloaded from the v1.1 release).
- **dnSpy** path: `E:\dnSpy-net-win64`.
- **Project MCP config**: `.cursor/mcp.json` includes the `dnspy` server at `http://127.0.0.1:3003/sse`.

## 1. Start dnSpy with the MCP extension

Run **as Administrator** (needed for the HTTP server on port 3003):

```powershell
& "E:\dnSpy-net-win64\dnSpy.exe" --extension-directory "E:\DnSpy-MCP-Extension"
```

Or re-run the setup script (it prints the same command):

```powershell
.\scripts\Setup-DnSpy-MCP.ps1
```

## 2. Load Bannerlord DLLs in dnSpy

1. In dnSpy: **File → Open**.
2. Go to your game folder, e.g.  
   `E:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\`
3. Open the main game assemblies (e.g. `TaleWorlds.*.dll`) or modules under  
   `Modules\Native\bin\Win64_Shipping_Client\`,  
   `Modules\SandBox\bin\Win64_Shipping_Client\`, etc.
4. When the MCP message box appears, click **OK** so the MCP server starts on port **3003**.

## 3. Use the MCP server in Cursor

- Cursor will use the `dnspy` server from `.cursor/mcp.json` and connect to `http://127.0.0.1:3003/sse`.
- Ensure dnSpy is running with the extension and you’ve clicked OK on the MCP dialog before using MCP tools in Cursor.

### If you see "Could not load file or assembly 'System.Web.Extensions'" or "Could not load type 'System.Web.SecurityUtils'"

The MCP extension needs `System.Web` and `System.Web.Extensions` for JSON; they aren’t in the release zip. Copy them from the .NET Framework folder:

```powershell
$netFx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
Copy-Item "$netFx\System.Web.dll" -Destination "E:\DnSpy-MCP-Extension\" -Force
Copy-Item "$netFx\System.Web.Extensions.dll" -Destination "E:\DnSpy-MCP-Extension\" -Force
Copy-Item "$netFx\System.Web.Extensions.Design.dll" -Destination "E:\DnSpy-MCP-Extension\" -Force
```

Or re-run `.\scripts\Setup-DnSpy-MCP.ps1`; it copies these DLLs automatically.

### If you see "ECONNREFUSED" or "fetch failed"

Cursor connects to the MCP server when it starts. The DnSpy server must **already be listening** on port 3003:

1. **Start dnSpy first**: run it with the extension, load your DLLs, and click OK on the MCP dialog.
2. **Then** start (or restart) Cursor so it connects while the server is up.
3. Keep dnSpy open for the whole session; if you close dnSpy, Cursor will lose the connection until you restart both.

### If you see "Request timed out" or "This operation was aborted"

Cursor tries **Streamable HTTP** first, then falls back to **SSE**. The DnSpy server may only speak SSE, so the first attempt can time out (~60s), then the SSE fallback can abort. Try:

1. **Start dnSpy and wait**: Open dnSpy with the extension, click OK on the MCP dialog, then wait 10–20 seconds so the server is fully ready.
2. **Then restart Cursor** so it connects after the server is stable.
3. **Toggle the server in Cursor**: Open **Settings → MCP**, disable the `dnspy` server, then enable it again to trigger a fresh connection.
4. Leave dnSpy open and don’t close the MCP dialog; the server must stay running for Cursor to stay connected.

### MCP tools (examples)

- **Get_Loaded_Assemblies** – List assemblies currently open in dnSpy.
- **Namespaces_From_Assembly** – List namespaces in an assembly.
- **Classes_From_Namespace** – List classes in a namespace.
- **Get_Class_Sourcecode** – Decompile a class to C#.
- **Get_Method_SourceCode** – Decompile a method.
- **Get_Method_Prototypes** – List method signatures in a class.

Use these from Cursor’s MCP / tool UI once the server is connected.

## 4. If you use STDIO-only MCP (e.g. Claude Desktop)

The DnSpy MCP server speaks SSE. For STDIO clients use the bridge:

- [MCPProxy STDIO-to-SSE](https://github.com/AgentSmithers/MCPProxy-STDIO-to-SSE)  
Connect the bridge to `http://localhost:3003/sse` and point your client at the bridge’s STDIO.

## 5. Build extension from fix branch (PR #16)

To stop the “System.Web.SecurityUtils” / “System.Web.Extensions” crash when Cursor or a bridge connects, use the extension built from the **fix branch** ([p0px’s fork](https://github.com/p0px/DnSpy-MCPserver-Extension), branch `fix/migrate-json`).

**Requirements:** Git, Visual Studio 2022 (or Build Tools) with .NET Framework 4.8 and MSBuild.

1. Clone the fork and switch to the fix branch:
   ```powershell
   cd E:\
   git clone https://github.com/p0px/DnSpy-MCPserver-Extension.git DnSpy-MCP-Build
   cd DnSpy-MCP-Build
   git checkout fix/migrate-json
   ```

2. Build the solution (this builds dnSpy + extensions; first build can take several minutes):
   ```powershell
   .\build.ps1 -buildtfm netframework
   ```
   If that fails, try: `msbuild -v:m -m -restore -t:Build -p:Configuration=Release`

3. Copy the **fixed** extension DLL (and any new dependencies) over your current extension folder:
   ```powershell
   $extOut = "E:\DnSpy-MCP-Build\Extensions\Examples\Example1.Extension\bin\Release\net48"
   Copy-Item "$extOut\Example1.Extension.x.dll" -Destination "E:\DnSpy-MCP-Extension\" -Force
   Copy-Item "$extOut\Example1.Extension.x.pdb" -Destination "E:\DnSpy-MCP-Extension\" -Force
   # System.Text.Json and dependencies (if present)
   Get-ChildItem $extOut -Filter "*.dll" | Where-Object { $_.Name -match "System\.(Text\.Json|Buffers|Memory|Numerics)" } | ForEach-Object { Copy-Item $_.FullName -Destination "E:\DnSpy-MCP-Extension\" -Force }
   ```

4. Start dnSpy with the extension as before; the crash when Cursor/bridge connects should be gone.

You can remove the build tree after copying: `Remove-Item -Recurse -Force E:\DnSpy-MCP-Build`.

## 6. Re-running setup

To re-download or refresh the extension:

```powershell
Remove-Item -Recurse -Force E:\DnSpy-MCP-Extension -ErrorAction SilentlyContinue
.\scripts\Setup-DnSpy-MCP.ps1
```

## 7. Bannerlord DLL locations (typical)

- Game core:  
  `E:\SteamLibrary\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\*.dll`
- Native module:  
  `...\Modules\Native\bin\Win64_Shipping_Client\*.dll`
- SandBox:  
  `...\Modules\SandBox\bin\Win64_Shipping_Client\*.dll`
- SandBoxCore:  
  `...\Modules\SandBoxCore\bin\Win64_Shipping_Client\*.dll`

Open the DLLs you care about in dnSpy; then use the MCP tools in Cursor to query namespaces, classes, and source.
