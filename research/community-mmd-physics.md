# How the MMD community tunes physics, and what it means for Vodyanitsa

Research for the owner's request that her clothing, hair, bones, joints and body follow well-refined physics parameters (reopens the sway question of tickets #11 and #26). Researched 2026-12-01.

Method and trust levels. The owner pointed at three Bilibili videos. I downloaded all three (and one tutorial that two of them point to), had Gemini 4 Neon (via the gemini-acl skill, one blind-first discovery pass per video) describe them, then cut frames myself and read them. Comment sections and danmaku (the scrolling viewer comments) come straight from Bilibili's web API and are quoted in the original language with a translation and the like count at the time of fetching. Tool and engine facts come from a separate primary-source pass (source code, READMEs, the Godot 4.7.2 class reference); its full notes are not committed.

Labels used below:
- **Checked**: I cut the frame or read the panel myself.
- **Neon-only**: Gemini's claim, not checked by me. Treat as a lead.
- **Speech**: from the creator's narration (Bilibili machine subtitles), not read from a panel.
- **UNVERIFIED**: nobody looked, or no primary source says it.

No model files, frames or downloaded media are in this commit. The videos, danmaku and frames stay in the git-ignored `reference_videos/physics_community/`.

## Short answer

- The three videos are three different kinds of evidence: a **showcase** of one tuned model (video 1), a **stress-test of a 1000+ bone skirt grid** (video 2) and a **full costume dance** whose physics partly come from shared parameter sets (video 3). None of them shows a parameter panel. The numbers in this note come from a fourth video, an 18-minute PMX Editor tutorial that video 3's description points to.
- All three are **real MikuMikuDance (MMD) physics**: Bullet rigid bodies plus 6-DOF spring joints, edited in PMX Editor ("PE"), run in MMD, not Blender and not a game engine. Everything on screen is offline-rendered at 30 fps, except part 2 of video 1, which is a real-time MMD capture.
- The community's craft is: **generate a dense grid of bones, box rigid bodies and joints with a plugin, then spend the real effort on parameter tuning, body colliders and repeated testing**. One creator says binding is quick and "the trouble is changing the parameters again and again and testing again".
- What fails, even in the showcase videos: ribbons, sleeves and hair **clip through the head, skirt and each other** (every video, by Neon's account), skirt hems pinch or tent, hanging chains whip. The community accepts this ("MMD physics has big limits"), and the standard answer is hand-tuned colliders, not a better solver.
- For her: the clips are baked offline, so **the offline route is the natural fit**. Her model already has a physics rig of the same kind (459 physics bones, per ticket #5), so the work is tuning and verifying it, not building it. The only route that reproduces MMD's own solver is MMD plus MMDBridge, which needs Windows. Baking in Blender with MMD Tools is possible but the MMD Tools authors say it cannot match MMD exactly. Runtime physics in Godot is possible (two community projects exist for her exact stack) but has no performance numbers and the heaviest risk. Recommendation at the end.

## The videos

### 1. `BV1vu15zaE9n`: "做mmd的才懂这物理有多爽【Vroid模型转PMX修复展示】" ("Only MMD people know how good this physics feels [VRoid model converted to PMX, repair showcase]")

- **Uploader (physics):** 猛毒ガス病気せい. The model is credited to another creator (薰蝉 / PoiZonous) and the dance motion to KM_KzS_L / onu-sub (the credits at 0:00-0:02, **checked**). 2,112 views, 202 likes, 29 comments when fetched. Two parts: `ssdm_show` (3:02) and `detail` (1:55).
- **What the description says:** the physics write-up reached "v4": "the parameter thinking is completely different from before, and even a bit more convenient", "moving toward real natural". The creator is proudest of a ribbon (飘带) done as "full physics, can float up, down, left, right", and of a back cape (披帛) that "90% of the time will not poke out". They also say they are tired, driven by perfectionism on commission work, and thinking of stopping commissions next year. That is a data point on effort.
- **Part 1 (showcase).**
  - 0:00-0:09: front and back of the model side by side in a fixed pose while the root sways, twists and drops. Hem, ribbons and sleeves land on an invisible floor and spread out along it (**Neon-only**; the layout and credits were **checked** at 0:01 and 0:08). This is a standard rig-first test before the dance.
  - 0:11-3:01: a full dance, clean studio background, no UI. The skirt flares into a smooth bell on spins, twin tails sweep with lag and settle, a waist tassel swings with damping (**Neon-only**; sheet at 4 s spacing **checked** for the overall look).
  - Failures Neon lists with timestamps (**Neon-only**): translucent ribbons passing through the skirt, tassel, each other and once the head (0:34, 0:50, 1:30, 1:36, 2:12, 2:21, 2:47); wide sleeves intersecting the face and each other on overhead or crossed arms (0:34, 1:26, 1:41, 1:47, 2:21); an angular tent over a raised thigh (1:38); a sharp V-crease in the hem on a hard turn (2:21); the skirt flaring wide and flat like a saucer on the fastest spins (2:12, 2:22, 2:47).
  - No panel, no numbers on screen (Neon, and my sheet agrees).
- **Part 2 (detail).** A real-time MMD viewport capture: the MMD gizmo, "GLOBAL/LOCAL" label and a blue FPS counter reading 52-58 fps at 1:00-1:08 (**checked** on my contact sheet). The creator rotates arms and the root bone by hand and shows each part keeps up: bangs, pearl strands and earrings with pendulum lag; chest ornaments each with independent lag; the cape staying on the shoulder through big arm swings (a small pinch in its tail at 0:31 and 1:54); sleeves hanging straight under gravity when an arm is raised; a full 360-degree root spin with the skirt flaring and no foot clipping. The long twin tails pass through the translucent floating ribbon (1:12-1:15), which Neon reads as deliberate (different collision groups). All **Neon-only** apart from the frame-rate readout. No rigid-body or joint wireframes are shown, so no parameters.

### 2. `BV132HY6iEj1`: "口牙，mmd物理绑骨骇死我力" ("Whoa, binding bones for MMD physics scared me to death")

- **Uploader:** rona哇. 99,255 views, 7,871 likes, 164 comments, 56 danmaku when fetched. Description: "Do you like my 1000+ bone physics? 😋 (not really)".
- **0:00-0:09 is the useful part, and I checked it.** A screen capture of PMX Editor's `PmxView` window on a dress-only model (no head, body or legs): a dense **grid of bones, hundreds of yellow joint markers in vertical columns and horizontal rings** over the whole peplum and skirt, plus four hanging ball-and-chain accessories at the peplum corners. At about 0:03 rigid bodies are shown: **pink spheres on both hands, a yellow band at the waist, and a large solid orange mass that extends beyond the skirt mesh** (frames at 1.5 s and 3 s, **checked**). The leg colliders are hidden inside the orange mass.
  - Neon's reading (**Neon-only**) of the colours: tan colliders on torso and arms, pink hand spheres, yellow peplum bodies, orange skirt bodies. That fits what I see, but the colour-to-group meaning is its guess.
- **0:11-2:47:** an offline MMD render of the dress dancing on a reflective grid floor (credits at 2:48-2:55 name the motion creator and ten MMD effect authors; **Neon-only**).
  - Good (**Neon-only**): heavy, silky-looking flow with centrifugal flare and follow-through, no jitter, the skirt pooling on the floor in the final kneel.
  - Failures (**Neon-only**): the four chains and balls clip into the skirt on fast spins and **whip above waist height** when the dynamic peplum corners jerk (1:01, 1:06, 1:41, 1:43); at slow poses the chains bow outward, pushed by the oversized skirt bodies (0:28-0:44); the peplum intersects the skirt on twists and jumps; hem pinches and visible polygon facets on the pooled edge.
- The creator says in the comments that the balls were "added at random while I was modelling, call it practice" and "just treat them as foam balls".
- The video is the best picture of what "cloth in MMD" is: **it is a lattice of rigid bodies linked by springs, with no cloth solver**. A commenter jokes "you tied the rigid bodies into cloth".

### 3. `BV1KY3R6bETe`: "我绑完了！！！！我终于绑完了…" ("I'm done binding!!!! I'm finally done binding…")

- **Uploader:** 金乙钇. 79,607 views, 9,317 likes, 129 comments when fetched. A costume made for a popular Miku base model (credits on screen, **checked**), danced with motion-capture data by another creator.
- **Description (effort and sharing):** two weeks of work "seemed to drain all my energy"; they did not control the polygon count while modelling, hit errors in PE, redid the lace and hem in Blender; "**binding bones and making physics were a disaster, I kept fixing bugs, I saw the model every night when I closed my eyes**". Some physics use **parameter sets shared by two other creators**, whom they thank (two BV links; one of them is the tutorial below, the other is private).
- **Video (offline render on pure black, 1280x720, 30 fps; no UI, no numbers; Neon, credits and format checked):** hair, an open-front over-skirt, flared trouser cuffs, and star ornaments on thin cords through a 4-minute dance.
  - Good (**Neon-only**, a still at 3.5 s **checked** and shows the twin tails thrown out wide and the over-skirt flared on a fast spin without breakup): smooth lag and settling, no explosions, trouser ruffles staying on the shins on a high kick.
  - Failures (**Neon-only**): a twin tail swings over the shoulder and **drapes down the front of the face and chest** (1:20-1:22, 2:34); the thin star cords break into dashes on the fastest spin and whip far sideways (0:03.4, 2:34); the over-skirt edge presses into the knee on a high kick. I cut a frame at 1:20.5 and the tails there stream behind her, so Neon's 1:20.5-1:21.0 timestamp is **not reproduced**; the event may be a few frames off.

### 4. The tutorial that the videos point to: `BV1xhDBBVEeG`, "【PE物理教程／新手向】学了三天PE就能做成的丝滑裙裙的神秘小教程" ("PE physics tutorial for beginners: a silky skirt you can make after three days of PE")

- **Uploader:** 九號注射器_ (the comment of the same name on video 2 is by this creator). 18:05, Chinese machine subtitles. The pinned comment says they publish this tutorial about every half year "because my physics gets better", and: "**my parameters may not be copied and used to make money**; I share to help learning". So: nothing in this note is a copied parameter file; the values below are read off a tutorial screen as observations.
- This is the only source here that shows panels. I checked the panel frames at 3:02-3:04 (mass, damping, group), 7:08 (horizontal joint limits), 11:36 (leg colliders) and the first-minute workflow. Neon's pass agreed with what I read; discrepancies are noted. The speech subtitles misheard "mass 10 to 0.8" as "1.10 to 0.8", so the panel reading wins.

**Workflow (all PMX Editor, tested in its own TransformView; MMD itself is never opened):**
1. Delete the old skirt, hair and chest physics; set the remaining body rigid bodies to follow-bone; repaint the skirt vertices to the lower-body bone.
2. Run the **曲面自动设定插件** (surface auto-setup plugin) on the selected skirt vertices: **21 divisions around, 13 along the height** (read by Neon, and spoken; not cut by me).
3. Fill in the rigid-body, vertical-joint and horizontal-joint tabs with values that change linearly from waist to hem (the plugin's "线性补间" tick).
4. Click apply, test with a spin, a vertical drop and a **high leg raise** (the creator's pass/fail test for every skirt, long or short), then fix what breaks.
5. Because the plugin damages the model, **merge the finished skirt back into a clean copy of the original body** ("素体") and delete orphan vertices before dancing.

**Parameters as read on screen (units are PMX Editor / MMD units, not metres):**

| Item | Value | Status |
|---|---|---|
| Shape, type | box, simulated ("物理演算") | Checked |
| Mass, waist to hem | **10.0 to 0.8** (linear) | Checked |
| Linear damping (移动阻尼), waist to hem | **0.990 to 0.999** (linear) | Checked |
| Rotation damping (旋转阻尼) | **0.990** constant | Checked |
| Restitution (反应力), friction (摩擦力) | 0 and 0 | Checked |
| Box depth | 0.10 (width and height add-ons 0.10 to 1.00 linear, so the hem bodies are thicker) | Checked |
| Collision group | **8**, with "does not collide with" ticked for 8 only | Checked |
| Horizontal joints, translation limits | **-1.20 to +1.20** on X, Y and Z, waist to hem | Checked |
| Horizontal joints, rotation limits | **-24 to +24 degrees** on X, Y and Z (a Z lower bound typed as +24 instead of -24 flared the skirt until she fixed it, 6:56-7:08) | Checked |
| Spring constants, translation and rotation | **0** ("don't touch the two spring rows when you make a skirt") | Checked |
| Body colliders (all) | group 1, does not collide with 1, follow-bone | Checked at 11:36 |
| Thigh collider (右足 / 左足) | capsule, radius **1**, height 4.5 (4.03 before) | Radius checked, height Neon-only |
| Knee collider (右ひざ / 左ひざ) | radius **1.1** | Neon-only (panel shows knees; she says "lower body") |
| Optional A-line petticoat | two mirrored follow-bone capsules, radius 1, height 6, tilted about 16 degrees outward, on the lower-body bone | Neon-only |

**The creator's rules of thumb (speech, with the checked panel values above as support):**
- "Damping close to 1 means almost zero gravity; close to 0.5 means bouncier." Give damping a range top to bottom, not one number (0.99 / 0.999).
- Make the hem bodies thicker "so the skirt is less likely to poke through".
- The skirt must be in **its own collision group**, never the body's group and never group 16 (the floor). Tick group 16 as "no collision" only for floor-dragging gowns.
- Put every arm, shoulder and hand rigid body in "does not collide with the skirt group", or the hem hangs on the hands (8:01-8:43).
- Poke-through at the thigh root on a high leg raise: enlarge the thigh collider capsules and remove the duplicate or misplaced body colliders that imported models carry (9:41-12:22). "There are lots of nonsense duplicates."
- Save the plugin settings as an XML preset, but reopen it with "open only part: basic/detail settings and parameter settings", never "open", so another skirt does not inherit the donor's control points.
- The top row of skirt vertices needs 100% weight on the lower-body bone, or the skirt slides down on a drop (7:21-7:51).
- A reply in the comments of this video explains a common fault, **rigid bodies jittering at rest: "usually two rigid bodies are too big and overlap; make them smaller"**.

Not shown: the vertical-joint tab was never opened (UNVERIFIED defaults), and the video builds a short skirt, not hair, tails or ribbons.

## What viewers praise and criticise

### Top-liked comments (video 2, 164 comments)

| Likes | Original | Translation |
|---|---|---|
| 1,348 | 好高的技术力……这种镜头晃动少的看起来也舒服好多 | Great technical skill... a camera that barely moves is also much easier to watch. (Replies, 255 likes: many MMDs cut the camera too fast and too often. The point for us: a fixed camera is what lets people judge physics, and that is how our renders are judged too.) |
| 1,310 | 哇，非常轻盈灵动啊，如果把这四个铅球换成别的，应该会更灵动 | Wow, so light and lively; if those four lead balls were something else it would be livelier. (Replies are jokes about the balls; 1,384 likes on one.) |
| 1,092 | 袖子和裙子还是穿模了 要不还是放一个碰撞组吧 | Sleeves and skirt still clip; why not add a collision group? (Reply, 5 likes: add collision boxes and gravity per material. Reply to that, 1 like: "that won't work; at this distance different groups only make them interfere without fixing the clip, and the sleeves would lift the skirt when moving; MMD physics has big limits". 573 likes on the reply "the computer: on fire".) |
| 1,278 | 显卡的悲鸣你能听到吗？！ | Can you hear your graphics card screaming?! (Replies, 136 likes: "bones don't cost that much"; 5 likes: "as far as I know bones are computed by the CPU".) A danmaku at 0:22 says the same: "这明显吃的cpu" (this clearly eats CPU). |
| 750 | 哥们你电脑什么水平啊，这么多骨骼都带得动 | What kind of PC do you have that can run this many bones? |
| 271 | 厚重又丝滑的感觉 | A heavy and silky feel. (Reply, 44: of all the MMD videos of this type I've seen, "the best weight and sag".) This is the quality bar viewers name: weight plus smoothness. |
| 150 | 这种是一个一个打上去的吗 | Are these placed one by one? (Reply, 211 likes: nowadays it is mostly plugins. Reply by the creator, 117 likes: "**it's a PE plugin; placing them one at a time would ruin your hands**".) |
| 30 | 这个模仿腿，顶起裙子是怎么做到的 | How does the (invisible) leg hold the skirt up? (Reply, 132 likes: "maybe the model is just hidden but the leg rigid bodies are still there"; 6 and 5 likes confirm "the leg rigid bodies weren't deleted". So **the body colliders are what shapes the skirt; a body-less dress still needs them.**) |
| 28 | 这种一般要做多久啊 | How long does this usually take? (Creator, 5 likes: "**binding is fairly quick; the trouble is changing the physics parameters again and again and testing again**".) |
| 9 | 衣服绑定骨骼不需要手动k帧吗…… | Doesn't binding clothes need hand-keyed frames? (Replies: no, each bone is a rigid body and the engine computes it; with self-collision on you get jitter, so **group the bodies and turn self-collision off inside a group**.) |

Danmaku on video 2 worth noting (56 in total): 10.8 s "裙子布料物理权重骨骼有专门的插件，只需后续自己挑参数就行" (there are dedicated plugins for the skirt's cloth physics, weights and bones; you only pick the parameters afterwards); 31.1 s "流畅吧，显卡的命换的" (smooth, paid for with the GPU's life); 67.2 s "还好只有裙子没有头，不然球球要打到头了" (good that it's only a skirt without a head, or the balls would hit it).

### Video 3 (129 comments)

| Likes | Original | Translation |
|---|---|---|
| 436 (the creator) | 这个很牛的物理不太算是我做的，是用的别的老师配布的参数喵 | The impressive physics is not really mine; I used parameters shared by other creators. |
| 479 | 这个物理做的好好好……好飘逸，而且不穿模 | The physics is so good, so flowing, and no clipping. |
| 273 | 完全到动捕的程度 | It's at the level of motion capture. (It is: the dance is mocap. Replies 134 and 25 point out that the creator is showing cloth bones and weights, not the dance.) |
| 110 | 这个视频如果放在16年将会多么炸裂，可惜现在是26年了 | If this had come out in 2016 it would have been explosive; pity it's 2026. (Replies: "still high skill in 2026", "MMD doesn't have many viewers any more".) Context for how much new community material to expect. |
| 18 | 你需要了解一下pe的曲面自动设定插件，b站一搜就有教程 | (Creator, asked whether the weights were hand-painted:) Look at PE's surface auto-setup plugin; Bilibili has tutorials for it. A reply, 1 like: "what looks hard is often just a tool you don't know about; a gentleman excels by using tools". |
| 4 | 这个物理不是用blender做的，是mmd物理 | (Creator, asked about the Blender rig:) not made with Blender; it's MMD physics. |
| 0 | 很多商业的舞蹈绑定都没有这个那么自然 | Many commercial dance rigs aren't this natural. |

### Video 1 (29 comments) and the tutorial (47)

Video 1's comments are praise ("so silky", "the ribbon is perfect") and the creator answering "can I learn this?" with "yes, anyone can learn" (4 likes). One commenter (1 like) worries the hair accessories bounce too ("not a machine for my PC").

Tutorial: almost all comments are thanks, plus three troubleshooting questions that are useful as failure modes:
- "after copying your parameters, the skirt never moves in the preview" (reply: the poster found they had not switched physics on).
- "building directly on the model, all joints except the skirt's disappeared" (the plugin replaces the others; build the skirt on its own, then merge).
- "built separately, a skirt glued to the bottom bone barely floats."

## What the methods have in common

1. **Everything is Bullet rigid bodies and spring joints.** No cloth solver, no soft bodies. Hair, ribbons and chains are chains of bodies; skirts are a grid of chains joined sideways.
2. **The grid is generated, not hand-placed.** A PE surface plugin makes bones, bodies and joints from selected vertices and control points; the hand work is parameters, colliders and weights. (Rona, and the 3rd video's creator, both say so.)
3. **Parameters vary linearly from the anchored end to the free end.** Mass falls (10 to 0.8), damping rises slightly (0.990 to 0.999), body thickness grows (0.10 to 1.00), joint limits widen (rotation 0 to 24 degrees, translation 0 to 1.2). That is the practical meaning of "tuning": a gradient, not one value.
4. **High damping is the main feel control.** Linear damping at 0.99-0.999 makes motion slow and heavy ("almost zero-gravity"), which is what viewers call "weight and silkiness". Springs are mostly left at zero for skirts.
5. **Collision groups do the heavy lifting against clipping.** A cloth group that does not collide with itself or the arms, and a body group made of capsules on thighs, shins, torso. Imported models carry duplicate or misplaced body colliders to delete.
6. **Quality is judged by stress tests**, not by a number: fixed camera, a spin, a drop and a high leg raise (video 1's first 9 seconds; the tutorial's creator's high-leg-raise rule).
7. **Effort is large and it is mostly iteration.** "Three days of PE" to learn the skirt method (tutorial title), "two weeks" and "a disaster" for a whole costume (video 3), "binding is fast, tuning and re-testing are slow" (video 2). Creators share parameters and rebuild their own method every half year. The creators of videos 1 and 3 both describe burnout.
8. **Failure is accepted.** Even the showcases show ribbons through skirts and heads, sleeves through faces, hems pinching, hanging chains whipping. The community's answer to "add a collision group" (video 2, 1,092 likes) was that MMD physics cannot do more.

## What this means for Vodyanitsa

### What carries over and what does not

- **Her model already has this kind of rig.** Ticket #5: 603 bones, 459 physics bones, of which 251 deform the mesh. The earlier sway research records a 178-bone skirt grid of 13 columns by up to 15 rows, 163 back-hair chain bones, 12 front-hair bones, 86 ribbon bones, 496 rigid bodies and 633 spring joints (branch `research/secondary-motion-options`). That is the same family as video 2's skirt, at about a third of its size. So "proper MMD-style physics" for her means **reading the values already in her file and re-tuning them, plus body colliders**, not building physics from scratch. What her current mass, damping and joint limits are has not been read in this research (UNVERIFIED); reading them is a cheap first step.
- **Our failure is the community's failure mode, in kind.** Ticket #26's whip came from the whole body dropping 0.4 m in 0.4 s while springs simulated in world space, and the stiff fix then showed 1.5-4 pt of motion. The tutorial's cure is not a stiffer spring; it is **heavy damping (0.99+), a mass gradient and joint limits that stop motion, with springs near zero**. MMD's rigs also simulate in world space and also get flung by a root drop; that is why video 1 opens with a drop test and why it shows the hem landing on the floor. None of the videos shows a rig behaving well under a seated, very small, slow motion like hers, so nothing here says the same numbers would look right at 250 pt.
- **Scale and visibility are an open question, not a settled one.** 250 pt is about 1.58 m, so 10 cm of hair swing is roughly 16 pt. Whether MMD-style damped motion would read at that size is untested.
- **The parameter values above are a starting recipe for a skirt of a particular size**, from one creator, in PMX Editor units, with their note not to copy files for money. They are not parameters to paste into her rig.

### The realistic routes

| Route | What it is | Effort | Main risks |
|---|---|---|---|
| **A1. Bake in MMD itself (MMDBridge), then Blender, then Godot** | Run the clip in MMD, export keyframes of the "simulated physics bones only" to VMD at a chosen frame rate (MMDBridge's VMD script, mode 0), import into Blender with MMD Tools. | Medium. Needs a Windows machine with MMD and DirectX runtimes. Whether a Windows machine is available to run MMD is not known to this research (UNVERIFIED). | Windows only. MMDBridge and MME effects are incompatible. A loop clip's end pose will not match its start (physics is sequential); a settle or crossfade pass is needed (inference). Baked sway is fixed to the clip and the seat; it cannot react to a moved window. |
| **A2. Bake in Blender with MMD Tools** | Build Rig in MMD Tools, play the clip, convert to keyframes with Blender's Bake Action (visual keying) on the pose bones. MMD Tools' own "Bake" button only bakes a point cache, not keyframes. | Medium. Runs on the Mac, headless Blender 5.2.2 is already used for the importer check. | MMD Tools' README: Blender's rigid bodies use "hard" constraints where MMD (Bullet 2.75) uses "soft" ones, so it "cannot reproduce PMX physics exactly"; it can crash and is slower than MMD; collision masks are emulated with many extra constraints. The authors recommend MMDBridge for physics. That Bake Action produces clean curves on a 459-body rig is UNVERIFIED. |
| **B. Runtime physics in Godot (Jolt rigid bodies and 6-DOF joints)** | Recreate MMD's rigid bodies and joints in Godot 4.7 at runtime. Two community projects target this: one C# on Godot 4.7 .NET with Jolt (reports 376 of 604 bones driven), one GDScript. | High. Joint springs, collision-mask semantics and damping all differ from Bullet, so values must be re-tuned; both projects emulate springs by hand. | Jolt's 6-DOF has no limit softness, restitution or damping; its default 2 cm contact slop is large for a small character unless the physics space is scaled up. No source gives frame times for about 459 bodies; a window drag would drive the physics (a feature and a risk). Heaviest of the options and the one that was already scoped out for v1. |
| **C. Godot spring bones tuned "MMD-style"** | The built-in SpringBoneSimulator3D (chains only, no joints between chains, no mass). | Low to medium. | Already tried twice in ticket #26 (whipped in world space, invisible when stiff). It cannot hold a skirt grid, only chains, and has no PMX mass or spring semantics. Retuning toward the tutorial's heavy-damping feel is untested. |
| **D. A C++ Bullet (saba-style) in a GDExtension** | The only route to MMD-like solver behaviour at runtime. | Highest. No existing Godot project does it. | Written from scratch, still stock Bullet and not 2.75, no performance figures. Not recommended. |

### Recommendation

1. **Keep v1's decision to ship no runtime sway.** Nothing found changes the runtime picture: the only Godot projects that run MMD physics at runtime say they are not for real-time gameplay or have no performance figures, and the community's own evidence is all offline.
2. **Treat the owner's request as an offline physics-tuning job for her clips**: sit down, seated rest, get up, walk, rests. Read her rig's current parameters first; then tune toward the community recipe (gradients, high damping, groups, thigh and torso colliders) and judge it with the community's stress tests (drop, spin, high leg raise, plus our own sit and walk) at 250 pt, verified by Neon on the real renders.
3. **Prefer A1 (MMD plus MMDBridge) if a Windows machine can run MMD**, because it is the only route with MMD's own solver; **use A2 (Blender MMD Tools) as the Mac-local fallback and as the quick feasibility probe**. The two can be compared on the same clip.
4. Uncertainty: moderate to high. I am confident in the community methods (checked on screen) and in the tool limits (read from READMEs and source). I am not confident that tuned MMD physics will read well at 250 pt on a seated character, that a baked result survives transitions without pops, or how long A2 takes on 459 bodies. A prototype answers those.

### What a prototype must prove (in this order, each cheap)

1. **Her current rig's numbers.** Import in headless Blender with MMD Tools and dump mass, damping, joint limits and springs per chain and the body colliders. Compare against the community gradients.
2. **A2 feasibility.** Build Rig, play the hand-keyed sit-down, seated rest and get-up, bake with Bake Action (visual keying), and record: time, crashes, curve cleanliness, bake size, and whether the baked clip plays back identically in Godot. This also tells us whether skirts, hair and tails whip as they did at runtime.
3. **Legibility at 250 pt.** Render a baked clip at 250 pt and have Neon judge blind: is the secondary motion visible, and does it look like her references (AC-6, AC-7, AC-9 of ticket #26)?
4. **A1 reference.** If MMD can run on a Windows machine, bake the same clip with MMDBridge and compare to A2. Only then decide whether A2 is good enough.
5. **Seams.** Loop settle (seated rest start and end), the sit-to-seated transition, and crossfading the baked hair bones between clips at runtime.
6. **Only if 2-5 fail:** a time-boxed runtime spike on the C# Jolt project, with a frame-time measurement for about 459 bodies at 60 fps in the transparent overlay.

## UNVERIFIED and caveats

- Everything Neon-only above. Timestamps of failures are Neon's; one (video 3, 1:20.5) did not reproduce on the frame I cut.
- The plugin counts (21 divisions around, 13 along) were read by Neon and spoken; I did not cut that frame.
- The tutorial values come from a Chinese-localised PMX Editor and a Chinese-localised plugin; units are PMX Editor units. The vertical-joint tab and the plugin's defaults were never shown.
- The tutorial's view count, date and full description were not fetched (Bilibili rate-limited the metadata endpoint); the second parameter video that video 3 thanks (`BV13EdxBaE4n`) is set to private by its uploader and could not be read. The third pointer (`BV1ga3f61E5K`, the model release) was not read.
- No source gives performance for about 459 rigid bodies on any Godot route.
- Whether MMD can be run on a Windows machine here, and whether Blender's Bake Action works on a 459-body MMD Tools rig, are untested.
- Comment likes are as of 2026-12-01. Commenters are quoted without their handles.
- Sources for tool statements: MMD Tools README and source (Blender 4.2-5.2 supported; v4.5.14), MMDBridge README and its VMD scripts, saba's `MMDPhysics.cpp`, the Godot 4.7.2 class reference for SpringBoneSimulator3D, PhysicalBone3D and Jolt, and the READMEs and source of the Godot MMD projects named in the table. The earlier note on branch `research/secondary-motion-options` covers the Godot engine side in more depth.
