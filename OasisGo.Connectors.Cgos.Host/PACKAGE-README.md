# CGOS Connector v1.0.0

Windows x64 / Game Oasis connector package. Keep this folder intact.
In Game Oasis, open Connector Registration -> REGISTER EXE and select
KifuwarabeGo2026.Reference.Communication.Cgos.Host.exe.
The adjacent connector.json is read without executing the program.
Use a Game Oasis build with external connector registration support.

Server profiles, accounts, and engine settings belong to Game Oasis and are not
included in this package. Removing a registration does not delete this folder.
If you move this folder, register the executable at its new location.

--connector-info prints the package manifest without contacting a server.
The cgos-stdio v1 launch/control/event contract is documented in
docs/Dev/Connectors.md in the source repository.
