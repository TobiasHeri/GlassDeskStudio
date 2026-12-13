# Beiträge und Quellen für GlassWallpaper 1.9.0

Der vollständige MIT-Hinweis für die adaptierte Simulation und die Quellenangaben der Texturen stehen auch in der eingebetteten [LICENSE](../LICENSE). Hinweise für die bisherigen Szenen bleiben erhalten.

## Ausgelieferte Bestandteile

- Liquid Fluid adaptiert die Rechenschritte und Shader-Gleichungen in script.js aus [WebGL-Fluid-Simulation](https://github.com/PavelDoGreat/WebGL-Fluid-Simulation), Copyright (c) 2017 Pavel Dobryakov, MIT. In flow.glsl und LiquidFlow.cs werden Advektion, Wirbelverstärkung, Divergenz, Jacobi-Druck und Gradientensubtraktion für zwei gepackte GPU-Puffer verwendet. Keine Web-App, GUI, Audio- oder Demobibliotheken übernommen.
- Realistic Earth enthält die [Tagkarte](https://www.solarsystemscope.com/textures/download/2k_earth_daymap.jpg), [Nachtkarte](https://www.solarsystemscope.com/textures/download/2k_earth_nightmap.jpg) und [Wolken](https://www.solarsystemscope.com/textures/download/2k_earth_clouds.jpg) von [Solar System Scope / INOVE](https://www.solarsystemscope.com/textures/). Alle drei Karten gehören zum unter [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) angebotenen Textursatz. Die Dateien bleiben unverändert. Studio skaliert, beleuchtet und mischt sie zur Laufzeit. Das Vorschaubild enthält eine gerenderte Ansicht. Eine Glanztextur wurde nicht übernommen.
- Sakura Train verwendet eine für dieses Projekt mit OpenAI ImageGen erzeugte Hintergrundillustration. Zug, Blüten und Beleuchtung sind eigene Shader-Elemente. Keine Musik oder Originalgrafiken aus den Referenzen.
- Terrain, Leiterbahnen und Regentropfen wurden eigenständig für die bestehende OpenGL-Pipeline entwickelt. Die drei Quellen für Regen wurden nur als Referenzen verwendet. Aus Wavefield stammen weder Code noch die durch gesonderte Referenzrechte betroffene Vorlage.

## Analysierte Repositories

Die Spalte Lizenz gibt die gefundene Projektlizenz an. Sie trifft keine Aussage über mitgelieferte Fremdassets. Ausser dem oben genannten Fluid-Code wurde aus dieser Liste kein Quellcode in die Anwendung eingebunden.

| Repository und Stand | Lizenz | Betrachteter Ansatz |
|---|---|---|
| [Sadat-Rakib/Neon-SunRise · 7b607eda](https://github.com/Sadat-Rakib/Neon-SunRise/tree/7b607eda66481fd103a76e787fca5b47f1bd414f) | MIT | Vertex-Höhen und Partikel |
| [PSCactux/webgl-shader-lab · 12126e21](https://github.com/PSCactux/webgl-shader-lab/tree/12126e215a3f0d3fff0eb1a074bb67d4661de7f6) | MIT | Terrain-Shader |
| [librecosta/wavefield · ae012997](https://github.com/librecosta/wavefield/tree/ae01299725e49075069f63b5566d1638d753f377) | BSD-3-Clause | WebGPU-Linien, Referenzvorbehalt |
| [mrdoob/three.js · 61de141e](https://github.com/mrdoob/three.js/tree/61de141e9c36721b1a339eb497f3b9f6a9d68bdb) | MIT | Flächengeometrie |
| [ACherniske/Circuit-Pattern-Generator · 3a65c6e8](https://github.com/ACherniske/Circuit-Pattern-Generator/tree/3a65c6e8a0dc4c5ea135f47a7f98c2a6bc12edf2) | MIT | Verzweigungen und 45-Grad-Führung |
| [matarz/C_canvas · 76a7f8e7](https://github.com/matarz/C_canvas/tree/76a7f8e7823192eb08d041f54045570f3a072acb) | Keine eindeutige Freigabe | Canvas-Schaltkreise |
| [PavelDoGreat/WebGL-Fluid-Simulation · a2d29293](https://github.com/PavelDoGreat/WebGL-Fluid-Simulation/tree/a2d292931f19d9b3b9f564e23e6c32729d2121c3) | MIT | Simulation und Shader, siehe oben |
| [MasterKinjalk/FluidSimPlusPlus · 3cab3ebd](https://github.com/MasterKinjalk/FluidSimPlusPlus/tree/3cab3ebd175c89951a97d558ac8e09b516168899) | MIT | Getrennte Auflösungen |
| [PolrFlare/Webgl-Fluid2D-Desktop-Wallpaper · 0276ae3e](https://github.com/PolrFlare/Webgl-Fluid2D-Desktop-Wallpaper/tree/0276ae3eeaa6011d109d613aafee0561795d0e38) | MIT | Desktop-WebGL |
| [vvanhee/earth-wallpaper · 87509eaf](https://github.com/vvanhee/earth-wallpaper/tree/87509eafd7e4e16fdbfc6aaad1a548f3de9a6a77) | MIT | Sonnenrichtung, Glanz, Atmosphäre |
| [bobbyroe/threejs-earth · be941eec](https://github.com/bobbyroe/threejs-earth/tree/be941eec8a97e12aed470b88f99da79bf8e60276) | MIT | Fresnel-Rand |
| [rocksdanister/rain · 55d90619](https://github.com/rocksdanister/rain/tree/55d90619c2ba0cfc68c81f6b39f8d2dc64e8072b) | CC BY-NC-SA 3.0 | Visuelle Regentropfen |
| [codrops/RainEffect · 5270be66](https://github.com/codrops/RainEffect/tree/5270be663903883ae585858216b656120d8d4cd5) | Codrops-Bedingungen | Brechung |
| [frmlinn/raindrops-v2 · 6e959116](https://github.com/frmlinn/raindrops-v2/tree/6e95911694bac6bafd1aadbc0e85fbd9a2e56ada) | MIT | Tropfenmodell |
| [Kenton-GMI/sakura-crossing · de01898e](https://github.com/Kenton-GMI/sakura-crossing/tree/de01898e89c7f6ab3fad93fa802f0f5ac66fbd81) | MIT | Zug, Wind, Blüten und Bäume |
| [Isk5434/sakura-city · de0f35e0](https://github.com/Isk5434/sakura-city/tree/de0f35e0ad5175b212a1ecaf1d9cd154952004c9) | Keine eindeutige Freigabe | Häuser und Äste |
| [danymaniglie-cmyk/3d-Sakura-crossing · 2e7b6236](https://github.com/danymaniglie-cmyk/3d-Sakura-crossing/tree/2e7b62361f2a22999185be8f899693ebdfb8bbf6) | GPL v3 | Szenenaufbau |
| [ObayM/sakura · 190f19bf](https://github.com/ObayM/sakura/tree/190f19bf81fd52e69b02887c34ffb4ffb1c9769c) | MIT | Blütensimulation |
