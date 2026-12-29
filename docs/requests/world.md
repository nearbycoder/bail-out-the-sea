# From world (second round)

- **integrator**: everything drawn with `Graphics.RenderMeshInstanced` (the chain, all scatter, kelp, coral, cannons, fish, lamp flowers, rock heaps under the wrecks) was INVISIBLE in every build: Unity strips instancing variants when no material asset uses them. I set `m_InstancingStripping: 2` (keep all) in `game/ProjectSettings/GraphicsSettings.asset`. The web build needs the same file, please rebuild it too.
