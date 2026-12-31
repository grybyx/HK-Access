# Third-party components

The release ZIP of HKAccess bundles the following components unchanged. They are not part of this repository's source code.

| Component | Version | License | Source |
| --- | --- | --- | --- |
| BepInEx (`BepInEx/core`) | 5.4.23.3 | LGPL-2.1 | https://github.com/BepInEx/BepInEx |
| UnityDoorstop (`winhttp.dll`, `doorstop_config.ini`) | 4.4.0 (shipped with BepInEx 5.4.23.3) | LGPL-2.1 | https://github.com/NeighTools/UnityDoorstop |
| HarmonyX (`0Harmony.dll`) | shipped with BepInEx 5.4.23.3 | MIT | https://github.com/BepInEx/HarmonyX |
| MonoMod, Mono.Cecil | shipped with BepInEx 5.4.23.3 | MIT | https://github.com/MonoMod/MonoMod, https://github.com/jbevain/cecil |
| Room map `BepInEx/plugins/HKAccess/HKAccess_Raumkarte.txt`, generated from the logic data of RandomizerMod by homothetyhk and contributors (`RandomizerMod/Resources/Logic` and `Data`, commit cad3d5a) | 2026-04-12 | LGPL-2.1 | https://github.com/homothetyhk/RandomizerMod |
| Prism by Ethin Probst (`BepInEx/plugins/HKAccess/prism.dll`, Windows x64) | 0.18.3 | MPL-2.0 | https://github.com/ethindp/prism |

Not bundled, downloaded only after your confirmation when you turn on On Demand Scene Description: [llama.cpp](https://github.com/ggml-org/llama.cpp) (MIT) and one of the AI models listed in `dist/catalog.json`, each under the license shown in the mod menu before the download.

The source code of these components is available at the links above. You can replace them with your own builds of the same versions.

Prism (prism.dll) is unmodified and licensed under the Mozilla Public License 2.0. Its source code is available at https://github.com/ethindp/prism (release v0.18.3). The release ZIP contains its license text and NOTICE, with the licenses of the libraries it contains, in `BepInEx/plugins/HKAccess/licenses/prism/`. HKAccess calls it from `src/SpeechServer64/HKAccessSpeech64.cs`.

The room map is a separate text file that HKAccess reads at runtime; it is not compiled into HKAccess.dll. It was converted (simplified conditions, PlayerData names) by `tools/atlas/gen_atlas.py`, which is part of this repository and also licensed under LGPL-2.1. You may replace the file with your own version generated from RandomizerMod's data.

The LGPL-2.1 text is in `BepInEx/plugins/HKAccess/licenses/lgpl/LGPL-2.1.txt`.

Hollow Knight is © Team Cherry. HKAccess is an unofficial fan mod and contains no game files.
