# Neon City Racing • verification record

The target is the supplied Unity 2022.3.62f3 project, with the Built-in Render Pipeline, linear colour and the existing keyboard input system. Neither a licensed Unity Editor session nor a Windows player was available during packaging. Complete the live checks below before demonstration.

## What changed

- The original SampleScene and Track6-1 maps now appear as NeonDowntown and NeonSkyline in Build Settings. Both retain their original scene GUIDs, GameObjects, transforms and imported model instances. Individual serialized properties, materials, colliders and component bindings were edited directly. The edits were made outside the graphical Editor. No script builds a level or spawns a car.
- The original prefab assets are Kenney's sedan-sports, race and building-skyscraper-a. Each scene still has its own physical decks, two drivers and separate camera references. The road kit in the handoff was unused. Unreferenced city models and the previous machine's caches, IDE output and logs were excluded. The package manifest retains built-in modules and uGUI, without the unused registry packages.
- The scene contains the race manager on the finish trigger. Five numbered triggers comprise four checkpoint gates plus the finish. Road colliders use layer 8. Game code uses a shared collision footprint and separate input and progress per car. Steering returns to centre. The default forward cap is 19 m/s, rising to 25 on speed pads or 28 during nitro. A nitro charge lasts three seconds. These settings suit the short decks and the two-lap format in the handoff.
- Art uses dark road panels, cyan or pink edge lighting, a layered night sky and distinct pickup symbols. The custom materials provide the neon look without an added render pipeline. The bar at the bottom of a wide viewport shows both drivers' progress on the current lap.

| Saved scene | Reference | Grid Z | Gate positions along Z | Finish Z | Interactive tiles |
|---|---|---:|---|---:|---:|
| NeonDowntown | 5-3 | -20 | 70, 136, 228, 278 | 372 | 19 |
| NeonSkyline | 6-1 | 0 | 72, 160, 240, 328 | 386 | 21 |

## Checks completed outside Unity

- Parsed the project and both serialized scenes. Checked unique IDs, local and external references, enabled scene order, two cars, camera links, one enabled listener per scene, assigned audio, effects, all five tile types and the corners of both return slots at all four gates.
- Opened the two car models and the skyscraper FBX in Blender. Decoded 14 audio assets. These checks do not measure in-game sound levels.
- Parsed all eight C# files and compiled the runtime and editor code with Roslyn against auxiliary UnityEngine 2021.3.33 and UnityEditor 2018.1.6 reference assemblies. No auxiliary assemblies are shipped. The target Editor must still import and compile the project.
- Checked four vertex and four fragment programs with glslang using stand-ins for Unity's built-in include functions. This checks HLSL syntax outside Unity. ShaderLab import, GPU rendering and the appearance of both camera views remain unverified.
- A separate C# harness exercised the actual controller, gate, tile and race-manager code with simulated input, 0.02-second steps, gravity, axis-aligned support and triggers taken from the scene files. Each of the four individual driver/track runs reached the finish twice, with all eight ordered checkpoint passes. Both two-driver simulations produced a winner in lap two. The harness checked separate and simultaneous falls, grid return, reverse crossings, gate skipping, pause, a close finish, shield use, nitro and timer expiry. It does not reproduce Unity PhysX contact resolution, camera rendering, native input or audio playback.

## Live checks on the presentation computer

Run **Neon City → Validate Both Tracks** while outside Play mode. This command inspects scene references, models, checkpoint order, tile types, resources and shader support. It leaves the saved tracks unchanged.

- [ ] Check the Console after import. Open NeonDowntown and press Play. Test Play, How to Play, Settings, both splits, both track choices and the countdown lock.
- [ ] Use two sets of keys simultaneously. Check steering, reverse, handbrake, manual jumps, camera targeting, car collisions and impacts against the outside rails.
- [ ] Drive both routes, including the Downtown narrowing after gate 3 and the Skyline side lanes after the central strip. Test all jump landings at both normal and boosted speeds.
- [ ] Fall before gate 1 and after each checkpoint. Reset both cars together. Try reversing across a gate. Confirm that the other driver's progress is unchanged.
- [ ] Use each colour of tile. Check engine pitch, sound levels, impact, pickup, brake and victory sounds. Inspect the boost, jump, smoke and respawn particles.
- [ ] Pause during the countdown and during a lap. Check the clock. Complete both laps, restart, switch courses and check the saved record for each track.
- [ ] Build Windows x64, launch the executable on the presentation computer and repeat the two-player checks. Keep the complete player folder together. Check frame rate and screen readability at the chosen resolution.
- [ ] Enter real names and actual contributions in the one-page English PDF, save it and reopen it to check the entries before submitting.
