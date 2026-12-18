# Immersion round · Runbook

Unity 6000.3.25f1; play entry `Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity`.

Test profiles: from project root use `python3 Tools/TheSixthChime/prepare_test_profile.py immersion-20261218-2254 <case>`; pass returned absolute path as `SIXTH_CHIME_TEST_ROOT` before launching Unity. Do not use production data. All new output under `Logs/TheSixthChime/immersion-20261218-2254`.

Windows build to fresh `Builds/TheSixthChime/win64-<timestamp>/TheSixthChime.exe` under `WorldMergeBuild.Build`; do not overwrite old builds. Actual Windows testing remains tracked separately.

交接包 `TheSixthChime_Immersion_Windows_x64_WIP_20261218.zip` 包含完整 `win64-20261218-233858` 目录；解压后启动 `TheSixthChime.exe`。日志和 SHA-256 见 Evidence/windows-build.txt。
