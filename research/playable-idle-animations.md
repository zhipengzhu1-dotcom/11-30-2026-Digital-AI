# What her playable idle animations look like

Research for the wayfinder ticket "What do her playable idle animations look like?" (issue 22). It records how the playable Vodyanitsa stands at rest and what her two idle animations contain, measured from gameplay footage that the four earlier reference videos did not have. No decision is made here. It feeds the behaviour set, face life, the sway decision and the question of whether any prop comes into scope.

The footage, the frames and the detailed notes are kept in `reference_videos/` in the working copy and are not in the repository. This file is the text record.

## Answer in short

1. **She breathes at rest.** The standing rest is a loop exactly 2.00 seconds long. Her feet stay fixed, her head rises and falls by 0.2 to 0.3 % of her height, and both hands drift outward and back by about 1 % of her height. The earlier record, built from cutscenes, said no breathing was visible anywhere and that a breathing idle would be our own addition. That is true of cutscenes and wrong for the playable character.
2. **Her hair, skirt hem and Tails are never quite still at rest.** They sway by a few pixels with the breathing loop, most at the tips of the Tails. Her head, torso and legs barely move.
3. **She has two idle animations, and they are longer than the earlier research said.** The fish and bubble idle runs about 21 seconds (earlier estimate 17). The mirror and powder puff idle runs about 18 seconds (earlier estimate 15). In one capture 7.4 seconds of rest separate them, in another about 5.
4. **They play in the open world as well as on the character screen.** The earlier research had found them only as character-screen clips.
5. **Four props appear, each conjured and dismissed inside an idle.** A flying fish and a bubble she sits on in the first; a shell-shaped hand mirror and a small powder puff in the second. Each forms with sparkles in about a tenth of a second and dissolves the same way. Nothing is taken out of a pocket or put down.
6. **The first idle changes her body.** She switches to her fish-tailed form in a single frame, sits on the bubble for 17.7 seconds, and switches back. That form has its own outfit.
7. **A blink takes about a quarter of a second and the two gaps that could be measured are 4.1 and 4.2 seconds.** This agrees with the cutscene figures (a quarter of a second, every 3 to 6 seconds).
8. **She wears Collar version 1** at rest, in both idles and in the fish-tailed form.
9. **She says no sentence in either idle.** In the first she whispers wordlessly to the fish and giggles; in the second she hums.

## Sources

| Name here | What it is |
|---|---|
| The idle video | "Genshin Impact - Vodyanitsa Idle Animation", YouTube channel Zhou Game (a fan channel), uploaded 2026-09-26, `youtube.com/watch?v=l6C9cte47yw`. 55.25 s, 1280x720, a constant 60 frames a second. One unbroken take of the character screen: rest, first idle, rest, second idle, rest. Japanese voice. Every frame timing below comes from this video. |
| Thirteen Bilibili videos | Fan uploads showing her idles, her model, her skills or trivia, fetched with yutto. Used for the other voice languages, the open world, a close-up of her face, a second capture of both idles, and a seated pose. They are listed at the end. |

## How it was done

- **Gemini 4 Neon (medium), run through the `agy` CLI, did the watching and listening.** It described the idle video without any earlier notes, timing short events from frames it extracted, then went through the thirteen Bilibili videos, then compared its account with the earlier claims. It worked from 480p copies of the Bilibili videos.
- **The lead (Claude Fable 5.2) checked it.** Before reading Neon's report the lead measured the rest loop and the blinks with its own scripts. Afterwards it re-timed every transition Neon reported on crops it extracted itself, and looked at 1080p copies of the Bilibili videos for the claims that matter here.
- **A local speech recogniser was the second witness for words.** It returned nothing usable from the quiet idle video, but on another capture of the same two idles it returned the same Japanese sounds Neon reported.
- **Neon then judged ten claims of this written record against the footage**, in a fresh session through the `gemini-acl` skill, each from frames it extracted itself: how the fish leaves, the bare-handed touch, the puff's first and last frames, the smile at the mirror, the frame count of a blink, the idles in the open world, the second capture, the looped close-up, the seated pose and the lozenge text. Nine passed. The tenth, the smile at the mirror, failed on two details and is corrected below: the lead had called the mouth open and the eye open again a few frames too early. Two earlier attempts at a fuller check of 22 claims ran out of time on Gemini's side and returned nothing.
- Statements below are marked where only one of these stands behind them.

## The standing rest

**Pose.** She faces forward with her feet about shoulder width apart and the toes turned slightly out, weight even. Her arms hang a little away from her body, elbows almost straight, hands open beside her thighs. Her head is upright and she looks straight ahead. She returns to exactly this pose after each idle.

**Breathing.** The rest is a loop of 120 frames, 2.00 seconds. Two independent measurements agree on the period; the lead's autocorrelation peaks at 1.97 to 2.00 seconds for the head and for each hand. She is 480 px tall in the footage.

| Part | Movement over one loop | As a share of her height | Who measured |
|---|---|---|---|
| Feet | none (0.02 px) | 0 | both |
| Head | 1.0 to 1.6 px up and down | 0.2 to 0.3 % | both |
| Hands | 4 to 6 px outward and back, both together | about 1 % | both |
| Shoulders | 1.2 to 2.1 px up and down | 0.3 to 0.4 % | Neon only |
| Chest | 0.1 px (lead) or 0.55 px (Neon) | not settled | they disagree |

The hands are furthest out about a third of a second into each loop. A close-up of her in the open world repeats with the same 2.0-second period, so the loop is not special to the character screen.

**Hair, skirt and Tails.** They move with the loop all the time. Neon measured the side locks at 3 to 7 px sideways, the skirt hem at about 4 px and the Tail tips at 4.5 to 7.5 px. The lead overlaid the two extremes of the loop and confirms where the movement is (hands, sleeves, skirt hem, side locks, Tail tips) and where it is not (head, torso, legs, feet), but did not measure its size. After an idle the hair and Tails settle into the loop a quarter to half a second after the body (Neon only).

## The first idle: the fish and the bubble

About 21 seconds: 21.1 s by Neon's segmentation, 20.9 s by the lead's script. Times are seconds from the start of the idle video.

| Time | What happens |
|---|---|
| 6.75 to 6.83 | Her right hand leaves the rest loop, then her head (Neon only). |
| 6.88 | A small glowing fish with wing-like fins appears beside her, followed by a four-point star flare. |
| to 7.75 | She turns her head to follow it. |
| 7.75 to 8.1 | She spins with her back to the viewer and one leg raised. Between one frame and the next her legs are replaced by a fish tail. There is no flash, only small bubbles. |
| 8.2 to 8.3 | A large translucent bubble swells under her and she settles on it sideways, the tail curving down. |
| 9.0 to 12.5 | She leans toward the fish, which hovers by her face, one hand braced on the bubble. |
| 13.5 to 14.5 | She sits up with a hand at her chin, as if thinking. |
| 15.0 | She raises an index finger. |
| 15.5 to 16.0 | Her head swings round with the eye narrowed for a moment, and she lifts an open hand toward the fish. |
| 17.0 to 19.5 | One hand cupped beside her mouth, she whispers to the fish, now right at her face. |
| 20.5 to 22.5 | Both hands cupped toward the fish, she whispers again. |
| 23.0 to 24.6 | She sits back with her hands clasped under her chin and her eye closed in a smile for about 0.9 s. |
| 24.4 to 24.9 | The fish glitters, darts away and vanishes in a star flash. |
| 25.6 to 25.8 | The bubble bursts. Between one frame and the next her legs are back. |
| 25.8 to 26.1 | A white glow covers her dress and sparkles scatter at her feet as she spins round. |
| 26.7 | Her feet land (Neon only). |
| 27.7 to 27.8 | She is back in the rest loop. |

**The fish-tailed form has its own outfit**: a cropped top that leaves the midriff bare, bare arms with loose rings at the wrists, long sheer fins at the hips, a scaled teal tail, and a large pale fluke with a ring ornament above it. Head, hair, flowers and Collar are unchanged. One Bilibili video shows it as a separate model in a model viewer (Neon only).

**Sound** (Neon heard it; the speech recogniser agrees on the other capture). A chime as the fish appears, a splash and a giggle as she sits, "hm?", "hmm...", "ah, ne ne" (hey, hey), then twice a whispered "kosho kosho kosho", which is the Japanese sound-word for whispering and carries no meaning, then a giggle as the fish goes. One Bilibili video plays the same idle in four voice languages: the Chinese, Korean and English tracks also give murmured, unintelligible whispering (Neon only), and the uploader of another says that even amplified the Chinese whisper cannot be made out (Neon heard it; the video's subtitle track has the same remark).

## The second idle: the mirror and the powder puff

About 18 seconds: 17.9 s by Neon's segmentation, 17.8 s by the lead's script.

| Time | What happens |
|---|---|
| 35.2 to 36.2 | Her left arm lifts first and she shifts her weight onto one leg with the other knee bent in (Neon only). |
| 35.67 to 35.77 | A hand mirror shaped like a scallop shell forms in her left hand at hip level, in golden sparkles. Her eye closes softly for about a third of a second as it appears. |
| 36.5 to 42.5 | She holds the mirror up at shoulder height and looks into it, head turned toward it. |
| 37.75 to 40.5 | Her right hand, empty, comes up to her Fringe and tidies it. |
| 42.75 to 42.87 | A small powder puff, held on her fingers by a strap, appears on her right hand in golden sparkles. |
| 43.0 to 46.3 | She dabs one cheek, then the other. |
| 46.5 to 46.6 | The puff fades away. |
| 47.0 to 48.5 | She stretches her left arm up and out to the side, the mirror above head height at arm's length, and looks up at it with her right hand at her chin. |
| 48.65 to 49.2 | She draws the mirror back in and smiles with her eye closed. Her eye is open again by about 49.3. |
| 50.6 to 51.5 | She lowers the mirror to her hip, her eye closing softly for about 0.4 s, and the mirror dissolves into golden sparkles. |
| 51.8 | Her arms are at her sides (Neon only). |
| 53.0 to 53.1 | She is back in the rest loop. |

**Sound** (Neon; the speech recogniser agrees on the other capture). A shimmer as the mirror appears, soft humming in two phrases, a satisfied "n!" as she holds the mirror out, a soft chime as it goes. One uploader points out that the mirror's face does not reflect (Neon; the caption is on screen in that video).

**Correction to the earlier research.** It described her as holding the mirror and the puff together and patting her face again after holding the mirror out. The puff is on screen for under 4 seconds in the middle. Her first touch is a bare hand tidying her Fringe, and nothing touches her face after the mirror is held out except her hand at her chin.

## The props

Sizes are Neon's pixel measurements against her standing height of 480 px. The lead compared them by eye with its own crops and found them consistent.

| Prop | Size next to her | On screen | How it comes and goes |
|---|---|---|---|
| Flying fish | about 0.11 of her height long | 18 s of the first idle | Appears in the air with a star flare; leaves by darting off and vanishing in a star flash. |
| Bubble | about 0.47 of her height across | 17.6 s of the first idle | Swells under her in a sixth of a second; bursts into wisps in a sixth of a second. |
| Hand mirror | about 0.18 of her height tall with its handle | 15.7 s of the second idle | Forms in her left hand in golden sparkles; dissolves at her hip the same way. |
| Powder puff | about 0.04 of her height across | 3.9 s of the second idle | Forms on her right fingertips in golden sparkles; fades out. |

Her weapon orb and the large free-standing microphone do not appear in either idle.

## Blinks and eye closures

- **At rest.** Four blinks fall in the 16 seconds of rest in the idle video. The lead's eye signal and Neon's count agree on all four and find no others.
- **Length.** Stepping through one frame by frame, the eye shuts within one or two frames, stays shut for seven, and reopens over seven: 15 frames, a quarter of a second. Neon counted 13 for each blink. The difference is which frame is called fully open. The cutscene figure was 14 to 20 frames.
- **Spacing.** Only one gap lies wholly inside a rest stretch: 4.13 seconds. A close-up Bilibili video gives one more, about 4.17 seconds. That video repeats every 6.0 seconds and is most likely a short clip looped by the uploader, so its other gap is not a real interval. Two gaps are too few to say whether she blinks on a timer.
- **Both eyes blink.** The right eye is under the Fringe from the front, but in the close-up its lash line can be seen closing with the left (Neon only).
- **Closed on purpose, inside the idles.** A closed-eye smile of about 0.9 s with her hands under her chin; a soft closure of about a third of a second as the mirror appears; a closed-eye smile of about half a second at the mirror (the lead reads her lips as parting slightly in the middle of it and Neon reads them as closed; at this size it cannot be settled); a soft closure of about 0.4 s as she lowers it.

## Where and when the idles play

- **On the character screen and in the open world.** A Bilibili capture taken in the game world shows her standing at rest, then the mirror idle, then the fish idle with the change of form, in that order.
- **They follow one another.** The idle video has fish then mirror; two other captures have mirror then fish. That fits simple alternation, but no capture is long enough to show a third idle in a row.
- **Rest between them.** 7.4 to 7.6 seconds in the idle video. About 5 seconds in a second character-screen capture, read at half-second resolution.
- **A spoken line while standing in the open world**, in Japanese, heard by Neon and returned almost word for word by the speech recogniser: she has spent too long on land again, her skin is dry, and she must get back in the water to rest. It belongs to her standing chatter, not to either idle animation.

## A seated pose in the game world

One Bilibili video shows her sitting in the middle of a sofa in a theatre. She sits upright with her knees together, her shins vertical and her feet flat. Her hands are clasped in front of her at the waist. Her hair comes forward over both shoulders, runs down beside her thighs and over the front of the seat, and the lilac tips curl at about ankle level. The Tails hang down the front of the seat. This agrees with the seated poses in her story quest and adds the detail of the hair coming forward over the shoulders.

Neon also cited a second moment in that video as seated. On the lead's frames she is standing there, in her rest pose, between two seated characters.

## What this changes in the earlier records

| Earlier statement | Where | What the footage shows |
|---|---|---|
| No breathing motion anywhere; a breathing idle would be our addition | official videos (issue 21) | The playable rest breathes on a 2-second loop. |
| At rest her hair hangs heavy and still | official videos (issue 21) | True in cutscenes. In the playable rest the side locks, skirt hem and Tails sway slightly all the time. |
| The fish-tailed form appears only in the official animations, never in game footage | official videos (issue 21) | True of those four videos. The playable character takes that form in the first idle. Fan videos also show it in swimming and in her skills (Neon only). |
| None of the six props appears | official videos (issue 21) | True of those four videos. Four of the six appear in the idles. |
| The first idle runs about 17 seconds, the second about 15 | character research (issue 17) | About 21 and about 18. The official clips it measured were shorter. |
| These are character-screen idles; in-world idles were not found | character research (issue 17) | The same two play in the open world. |
| She holds the mirror and the puff, and pats her face again after holding the mirror out | character research (issue 17) | The puff is there for under 4 seconds; see the correction above. |

## Reading for the companion

This section is interpretation, not finding.

- **A breathing loop now has reference numbers:** 2 seconds, head 0.2 to 0.3 % of her height, hands about 1 %, feet still. It is small; at the size she will be on a desktop it may be a pixel or two.
- **Sway.** The game keeps the Tail tips, skirt hem and side locks moving slightly even when she only breathes. That is a third look beside the two the cutscenes offered (still, or drifting as if under water).
- **Blinking** can keep the cutscene numbers: a quarter of a second, about every 4 seconds.
- **Gestures that need no prop and no change of form:** tidying her Fringe with a bare hand; a hand at the chin while thinking; a raised index finger; a hand cupped beside the mouth; hands clasped under the chin with a closed-eye smile; a soft eye closure of a third to half a second; a closed-eye smile of half a second.
- **If a prop comes into scope, the mirror carries the most.** It is in her hand for 15.7 of the second idle's 17.9 seconds, and that idle stays two-legged. The puff is brief. The fish and the bubble come with the change of form and its separate outfit; the Model on disk is her two-legged form only.
- **Props are conjured, not fetched.** A prop that forms in her hand with a sparkle needs no place to live on the desktop between uses.
- **Rhythm.** The game plays an 18 to 21 second idle after 5 to 7.5 seconds of rest. That is frequent for something that sits on a desktop all day; the spacing is ours to choose.

## Limits

- Frame timings come from one 720p capture. Her head is 71 px tall in it, so mouth movement and fine expression cannot be read. The capture also stalls for six frames just before the change of form, so times across that moment are good to about a tenth of a second.
- The rest stretches total 16 seconds. The blink spacing rests on two gaps.
- What triggers an idle, and how long the game waits before the first, is not shown.
- Sound in the idle video rests on one model. The words have a second witness only on another capture of the same idles.
- Prop sizes, shoulder movement, hair settle times and the accounts of most Bilibili videos rest on Neon alone. Neon made two errors that the lead's frames caught (how the fish leaves; a standing shot read as seated), and the lead made one that Neon's check caught (the smile at the mirror), so statements only one of them stands behind should be treated as probably right, not as checked.
- Neon and the lead disagree on chest movement at rest. Both figures are under a pixel.
- Nothing was checked in the game itself.

## The Bilibili videos

Identifiers are Bilibili video ids. "Checked" means the lead looked at its own frames from the 1080p copy.

| Id | What it shows | Used for |
|---|---|---|
| BV1fGht6dEmG | The fish idle in four voice languages, close up | the other languages (Neon; language labels on screen checked) |
| BV1V6ho6cEx9 | The fish idle in Chinese, then amplified | that the whisper has no words (Neon) |
| BV1yvhW6sEh5 | Open world, Japanese: rest, mirror idle, fish idle, skills | idles in the open world (checked); the spoken line and the idle sounds (Neon and the speech recogniser) |
| BV1FvaA6fEkh | Open world and character screen, both idles | closer view of the bare hand and the puff (Neon) |
| BV1VpHp6GEfH | Face and chest close-up at rest | blink gap, both eyes, 2-second loop (period checked) |
| BV1hYgn6qEqt | Character screen, both idles, then swimming and skills | second capture of both idles (checked) |
| BV12baz6BEs1 | Model viewer, both forms | the fish-tailed form as a separate model (Neon) |
| BV1RWso6JEBC | Slow camera orbit of her standing | Collar version 1 close up (Neon) |
| BV16daP6AERd, BV1VHh26YEg2, BV1C6HC6nEmm | Trivia and glitches | nothing on the idles (Neon) |
| BV1H11EzWEM4 | Slow motion of the end of her burst | she ends with arms spread, then a hand raised beside her head (partly checked) |
| BV1zutz6mEcT | Comic review with a seated shot | the seated pose (checked) |
