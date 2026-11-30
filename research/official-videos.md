# What her official videos and story quest show

Research for the wayfinder ticket "What do her official videos and story quest show about how she looks, moves, speaks and thinks?" (issue 21). It records what four videos show of Vodyanitsa in motion and in conversation, which the still model and the wiki text cannot. No decision is made here. It feeds the behaviour set, face life, the collar choice and the sway decision.

## Sources

| Tag | Video | Uploader | Length | What it is |
|---|---|---|---|---|
| v1 | [Character teaser, "A Song from the Heart"](https://www.youtube.com/watch?v=_8i1biMeuwA) | official channel | 2:59 | 2D animated short. She coaches a hungry young singer. |
| v2 | [Character trailer, "Tonight, We Sink as One"](https://www.youtube.com/watch?v=8Ty-Btue6OI) | official channel | 2:59 | Animated short with four spoken lines at the end. She leads a lonely child. No gameplay. |
| v3 | [Cutscene in which she sings for Odette](https://www.youtube.com/watch?v=p-aBsImjU_Y) | fan capture | 1:40 | In-game cutscene: a song, then a short spoken exchange. |
| v4 | [Her full story quest](https://www.youtube.com/watch?v=XtdamRSPNuk) | fan capture | 64:44 | In-game dialogue scenes at 60 frames a second. She is never the player-controlled character. |

Times are minutes:seconds from the start of the tagged video. Quotes are her lines unless another speaker is named.

The videos, frames, transcripts and the detailed notes behind this file stay in `reference_videos/` in the working copy, which is git-ignored. Nothing from them is committed.

## The findings that change something

1. **The second collar pendant is explained.** She wears version 1 in every readable shot of all four videos until 53:14 of the story quest. From her next appearance, at 55:41, she wears version 2 and keeps it on. In between, friends give her a miniature phonograph that she says "looks exactly like my necklace" (v4 49:36) and promises to wear the next time she sings. Version 1 is her everyday pendant. Version 2 is that gift.
2. **She has a fish-tailed form, in a different outfit.** It appears only in the two official animated videos, never in the game footage. A tail alone would not reproduce it: the top, sleeves and bangles differ too.
3. **None of the six separate prop models appears in any of the four videos.** She sings with empty hands, usually one of them on the pendant, and there is no microphone on any stage.
4. **Her game animation is mostly stillness.** She moves into a pose in about 0.3 to 0.6 seconds and then holds it for 1 to 5 seconds or longer. No breathing motion is visible anywhere.
5. **Seated footage exists, and shows what her hair does on a seat.** It is never tucked away: it lies across the cushion, spills off the side or front of the seat, or is brought forward over her shoulders.
6. **Blink numbers for the game model:** about a quarter of a second per blink, one every 3 to 6 seconds. A held closed-eye smile is a separate and more frequent expression.
7. **These videos do not show her playable idle animations.** The two idles named in the character research (the bubble and flying fish, the mirror and powder puff) come from gameplay, and there is none of her here.

## How this was made and checked

- **Coverage.** Every video was sampled onto time-stamped contact sheets: 3 to 4 frames a second for the short videos, one frame every 2 seconds for the story quest.
- **Analysis.** Eight analysts (Claude Opus 5.5) each took one short video or one fifth of the story quest. Each read every coverage sheet, then stepped through the shots she appears in at 10 to 60 frames a second, and tagged every claim with a time and a saved still. A script confirmed that all 1,804 time tags and 600 cited images resolve.
- **Verification by other models.** Three reviewers (Claude Opus 5.5, Claude Fable 5.2, Claude Sonnet 5.5) each took one lens: her look, motion and face, words and reasoning. Each first classified the pendant at a list of times before opening any analysis, then re-checked claims against frames they extracted themselves. Two more models from a different family (Gemini 4 Hydrogen and Gemini 4 Neon) did the same pendant classification, then described 15 short clips without seeing the analysts' claims and only afterwards compared. Every reviewer classified the pendant the same way at every time it was given: three reviewers on the two official videos, four on the cutscene, five on the story quest.
- **Words.** The on-screen subtitles of the story quest were read by character recognition on 1,942 frames, and about 65 quoted lines were checked against the picture. A local speech recogniser also transcribed all four audio tracks. Where sources disagree, the order of trust is: on-screen subtitle, official caption track, speech recognition, YouTube's automatic captions.
- **Sound.** None of the Claude models can hear. The two Gemini models listened to 16 short audio clips that had neutral file names and no captions. Their transcripts were compared with subtitles already confirmed, which showed that they do hear the words.
- **Corrections.** Every reviewer finding that changed this record was re-checked against freshly extracted frames, and where reviewers disagreed the frames decided. They are listed at the end.
- **A review of the method itself.** One of the Gemini models then audited the decision log and this record against the evidence. Its flags are folded in: unchecked timings are now marked, an arithmetic slip is fixed, and the limits below are stated more plainly.

## Limits to keep in mind

- **No gameplay of her.** No combat, no playable idle animations, no camera orbit of her model at rest.
- **Two of the four videos are stylised animation.** v1 is drawn in 2D and v2 is cinematic. Proportions, colours and motion there are not the game model's. In-game facts below come from v3 and v4.
- **All eight analysts were models of one family, and each lens had one reviewer from that family.** The two outside models reviewed 15 clips chosen by the lead, about two and a half minutes of footage, plus the pendant times.
- **Sound rests on two models from one family.** They agree on how her voice is delivered, but both mislabel who is speaking in places, so they are not used to settle attribution.
- **Not every frame was read.** 65 minutes at 60 frames a second is 233,000 frames. Shots without her were covered at one frame every 2 seconds.
- **Timings are good to about 2 frames** where they were stepped frame by frame, and to about 0.1 seconds elsewhere.
- **The fan captures carry the uploaders' claims** about game version and about the cutscene being "hidden". Nothing in the footage confirms them.
- **Interpretation is kept apart.** The section on what this suggests for the companion is a reading, not a finding.

## Her look, compared with the model on disk

### The collar pendant

| Where | Version seen |
|---|---|
| v1, all readable shots (0:47 to 2:33) | version 1 |
| v2, all readable shots, including the fish-tailed form | version 1 |
| v3, every shot | version 1 |
| v4 up to 53:14, including flashbacks and the scene where she receives the gift | version 1 |
| v4 from 55:41 (the performance) to her last close shot at 58:02 | version 2 |

- **The change happens off screen.** She is absent from 53:15 to 55:38. It does not change back in the footage.
- **What version 2 is.** The gift is a small recording device, named in the subtitles the "Happy-Quacky Phonograph Ducky" (Ineffa, v4 41:20). She says it "looks exactly like my necklace" (49:36) and that she will wear it "the next time I feel like singing" (51:04). After the show she says "I think the storage is full. Here you go." (56:40) and hands something over with her back to the camera, yet still wears version 2 afterwards.
- **How sure this is.** The gift object is never shown on its own. That version 2 is the gift is the reading that fits the timing and her lines, reached independently by one analyst and one reviewer. It is an inference, not something the footage states. One reviewer objected that a gift that looks "exactly like" her necklace should look like version 1, which version 2 does not.
- **The teal ring of version 1 glows** in dark scenes and reads flatter in bright light.

### Her two forms

- **Legs** in every shot of the game footage (v3, v4) and in every land scene of the animations.
- **Fish tail** only in v1 (an underwater fantasy, 1:04 to 1:08) and v2 (in several shots from 1:44 on).
- **The tail** is dark teal with a pattern of fine glowing lines and ends in a large sheer white and lilac fin.
- **The outfit that goes with it** (v2): a short top with a bare midriff, no sleeves, plain ring bangles, and sheer fin-like panels at the hips. Collar, pendant, flowers and ear fins are unchanged.
- **The change between forms is never shown.** Framing or hair hides it each time.

### Details that differ from the model, or that the model renders do not show

- **Only her left eye is visible.** The fringe covers her right eye in every close shot.
- **A marking on her left shoulder and collarbone.** The side is the same in every source. Its look varies: glowing cyan in some game close-ups, faint on the model.
- **A marking on her right leg**, visible in v1 and faintly in v4.
- **A drop earring** of pearls and a teal crystal on her left ear, and a pearl-chain headpiece across the back of her head.
- **Sandals** are silver in the 3D sources, as on the model. Dark sandals and dark nails appear only in the 2D teaser.
- **Hair length.** From behind it hangs to her calves or lower.
- **No winter clothing.** She wears the same outfit indoors and in snow.

### Props

- **None of the model's six separate props appears** in any video: no large microphone, bubble, hand mirror, powder puff, flying fish or orb. Two reviewers scanned all four videos for them: one read every coverage sheet, the other its own sheets at one frame a second for the short videos and one every ten seconds for the story quest.
- **What she does handle:** a hairbrush, a small lidded box and a throat lozenge (v1); a teacup, a quill, a letter and a notebook (v4). The lozenge is a small glowing blue-green bead, which one reviewer took for the orb; it is not.
- **Bubbles and translucent fish** appear in the animations only as background effects. A swan-shaped music box stands on a table beside her in the cutscene (v3 0:57) as set dressing.

## How she moves

In-game footage (v3, v4) unless marked. "Checked" means a reviewer re-timed it frame by frame. A timing without that word comes from one analyst and was not re-timed.

### Rhythm

- **Quick in, long hold.** Checked on three gestures: a hand to her chest arrives in about 0.4 s and stays 4.8 s (v4 48:25); arms fold in 0.25 to 0.6 s, depending on where the start is counted, and stay folded for 2 s or more (56:48); a hand rises beside her mouth in 0.3 to 0.6 s, holds about 0.8 s, then flicks outward in about 0.3 s and returns to folded arms (2:12, about 2 s in all).
- **Long stillness between gestures.** She holds a standing pose for 8.7 s with two blinks and a slight sway of the head (checked). She holds a seated pose on a sofa for 13 s, in a shot too wide to show blinks or small motion. A hold that an analyst timed at 7 s at a table turned out to contain a 2-second bowed head with closed eyes, on a sigh.
- **No breathing motion** was seen in any shot by any analyst or reviewer. This is cutscene footage; her playable idle animations may differ.

### Gestures she repeats

| Gesture | Where | Note |
|---|---|---|
| One hand on the chest or on the pendant | all four videos | her most frequent gesture; often with eyes closed |
| Both hands clasped at the chest | v2, v3, v4 | her singing and listening pose |
| Arms folded | v4 2:10, 51:10, 56:48 | a resting pose while seated, and a listening pose |
| One or both hands on the hips | v4 5:23, 25:20, 32:57, 57:47 | often turned partly away, eyes closed, smiling |
| Raised index finger | v1 2:30, v3 0:17, v4 4:43 | a small "one more thing" |
| Open palm held out | v2 2:20, v4 12:22 | about 0.4 s out, held about 2 s (one analyst) |
| Both hands over her face, rocking | v3 1:09 | bashful |
| Leaning toward someone with fists at her chest | v4 52:09 | curiosity, held about 2 s (one analyst) |
| Stifled laugh, hand to mouth | v1 1:27 | about 0.6 s to rise (one analyst) |

### Sitting and resting

Seated poses the reviewers confirmed in v4:

- **At a table on a high-backed chair** (1:16, 1:52): upright, hands together in her lap, or arms folded while she talks. She opens the scene with her head bowed and eyes closed for about 2 s, on a sigh.
- **On the front edge of a sofa** (3:19, 17:00, 32:02): knees together, both feet flat on the floor, hands in her lap or at her waist.
- **At a desk** (46:00 to 46:15): writing, then leaning her head on her fist.
- **On a chair alone, head bowed** (37:50): eyes shut for about a second, then she lifts her head and looks down, awake, and blinks once.
- **On the floor against a wall, hugging her knees** (46:24 to 46:42), shown from the side and then from directly above. This is her low-mood pose when alone.
- **Sitting down** takes about 0.35 s with a small rebound (3:03, checked). **Standing up** from a chair takes about 0.3 s (6:52, checked); one analyst timed a rise from a sofa at about 0.6 s (17:22). They look like short canned transitions.

Where her hair and the long tails of her outfit go when she sits, which no one had recorded before the review:

- **It stays in front of the backrest.** On a chair the hair runs down her back in front of the chair back, lies across the seat cushion and spills off the side. The lilac tips curl below seat level and do not reach the floor.
- **On a chair with an open back:** the hair bunches on the seat and continues through the gap under the back rail.
- **On a sofa:** the hair pools on the cushion beside and behind her hip, or hangs over the front of the seat to shin level. In two shots it is brought forward over her shoulders and into her lap.
- **Skirt panels and tails** rest on the cushion and hang off the front edge to near the floor, beside her calves.
- **Clipping.** Two reviewers and freshly extracted frames read the hair as lying on the seat, never through it. One reviewer read it as passing through chair backs. In the close shots a lock drifts sideways across the chair's uprights, which is probably what that reviewer saw; the widest shots are too small to rule clipping out.

### Standing, walking and turning

- **Standing poses while others talk:** one hand resting at her waist with the other arm loose; hands clasped low in front; weight on one leg.
- **Walk:** unhurried, narrow steps placed close to one line, with little arm swing. An analyst put it at about half a second per step; the method audit measured 0.55 to 0.6 s (43:12).
- **Turns:** head and upper body turn toward someone in 0.2 to 0.3 s without stepping (2:41, one analyst). In one shot she comes in fast with her hair sweeping the frame, stands with her back to the camera for about a second, then turns to face it in 0.4 to 0.7 s (58:33 to 58:35, checked).

### Hair and cloth

- **At rest it hangs heavy.** Standing still from behind, the hair barely sways (v4 11:10).
- **After a move it keeps going.** It settles about 0.3 s after a small head or arm movement and 0.5 to 0.7 s after a sharp stop or turn.
- **Drift.** Through most of v2 the hair floats as if under water, even on land. In the game footage a lock sometimes streams sideways while she stands or sits still (v3 0:59 to 1:03, v4 2:12 and 46:02). Reviewers disagree on whether that is a steady drift or the hair settling after a cut.

### While singing

- She stands planted with her feet together, eyes closed and head tilted, one hand flat on or folded over the pendant. The other arm makes slow sweeps to the side, and both arms open wide at a peak (v3 0:25). On stage she opens her arms and brings her hands into a heart at her chest in about 0.45 s (v4 55:41).
- She grips the pendant but never lifts it to her mouth.

## Her face

- **Ordinary blinks, game model, checked frame by frame by two reviewers:** 14 to 20 frames at 60 frames a second, typically about 16, so about a quarter of a second. That is 3 to 4 frames closing, about 7 shut, 5 to 7 opening. The spread comes mostly from which frame is counted as fully open. In her sad monologue they slow to about 0.5 s.
- **Blink rate, checked:** gaps of 2.7 to 6 s between blinks when she is not holding her eyes closed. One reviewer counted 8 blinks in about 31 s of close shots.
- **The official animations barely blink.** v2 ends on 3.8 s of open eyes; v1 has one blink two frames long. That is a property of those films, not of her game model.
- **The closed-eye smile** is her most frequent expression. Checked holds run 1.2 to 2.5 s; analysts report up to about 4.5 s. Because one eye is hidden, it reads like a wink in small images, but it is not one.
- **A held eye-close on a line** (v3 1:17, "Fine..."): shut for 1.2 to 1.5 s with a smile and a dismissive palm-out wave, on an audible sigh. The eye reopens slowly: half open after about 0.1 s, fully open after 0.4 to 0.5 s. Two reviewers had stopped the count at half open.
- **Gaze:** steady on whoever she is talking to, held for seconds. Sidelong and half-lidded downward looks appear as variations. Alone, her gaze is lowered and unsmiling.
- **Expression changes are quick:** 0.15 to 0.4 s from one to the next (analysts' timings, not re-timed).

## How she sounds

From two Gemini models listening to the same 16 clips without captions. Points are ones both reported unless marked.

- **Speaking voice:** middle to upper-middle range for a woman, crisp diction, bright with a slight breathy warmth.
- **Three ways of speaking:**
  - poised and measured, sometimes cool, when she performs or teaches (v1, v2, the monologue in v4);
  - higher, brighter and snappier when she teases or gives orders;
  - slower, softer and flatter when she is tired or alone.
- **The sound comes before the line.** She sighs or chuckles immediately before speaking, not after: a long exhale before a tired or honest line, a quick laugh before a tease. She comes in fast in banter and pauses before a punchline.
- **Livelier than the text reads.** One of the two noted that her delivery is more teasing and playfully dramatic than the subtitles alone suggest.
- **Her stage singing** (v1 at 1:36, v4 at 55:50) is classical operatic soprano with full vibrato and a full orchestra, in a language that is not English. Neither model could say whether the singer is the same performer as her speaking voice.
- **The cutscene song** (v3) is light and pure with little vibrato, in a storybook lullaby style, over strings, music-box chimes and a ticking clock. The models disagree on its tempo and metre.
- **The trailer** (v2) has a wordless vocal that builds from piano and strings to drums and full orchestra.
- **A caution.** Both models, independently, did not recognise the voice in the cutscene (v3) as the same woman as in the teaser and the story quest. They hear it as higher and more childlike. Nothing here can say whether that is her playing a role or a different recording.

## How she talks

Counts are from the on-screen subtitles of v4, about 232 distinct lines under her name.

- **She opens with a small sound in about one line in eleven:** "Hehe", "Heh", "Haha", "Hmph", "Hm". Also "Whew..." and a written "*sigh*".
- **Short orders and one-word beats:** "Sing it for me." then "Now." (52:22).
- **She turns people's words back on them**, or takes them literally: "Tickets to my shows don't grow on trees, y'know." (4:28).
- **Sound and hearing is her strongest thread:** 41 lines. "I'm a Water Imp, for goodness' sake!" (50:54), said of overhearing a whisper.
- **Food runs through her talk** in 14 lines, some literal, some as images. She says she has a huge appetite.
- **She speaks differently to different people:** formal and gracious with fans and staff, blunt but warm with friends, conspiratorial with juniors, long and lyrical when alone, stammering when surprised: "I... see. Okay, uh... I'll go clear the table!" (48:26).
- **"Lovely" is a pet name for one old friend only** (three uses). Soft tag questions such as "okay?" and "will you?" occur about eight times.
- **When it matters she drops the jokes:** "You're my friend. I want you to hear me sing." (12:28).
- **In the official teaser** her lines are short questions and gentle orders, and she finishes the other person's sentence: "Want to be a singer?" (v1 0:32).

## How she thinks

Each point rests on lines read from the picture. Points the reviewers judged overstated have been cut or narrowed.

- **She wants listeners, not status.** A handwritten ticket is her invitation to come and hear her. Flowers sent in someone's place do not count.
- **She knows people by sound.** She recognises visitors by their footsteps (47:26), overhears planning through a door, and says she hears the motives of people who trade her tickets.
- **She plans social moments ahead.** She chose a restaurant for an unwanted meeting: "Haha, no. It was a strategic choice." (2:07).
- **She teaches by asking.** In the teaser she withholds the remedy until the girl has answered "What do you want your voice to sound like?" (v1 0:56), and praises an honest motive: "I actually find it quite admirable" (0:47).
- **She carries a duty alone.** She sings the songs of the Water Imps who are gone and acts as their audience: "I'm the only one left." (34:29). "A song can't exist without an audience. It simply dies." (14:55).
- **She hears their voices.** Alone she answers them by name; to a worried friend she says they are "not real" (32:06). The footage does not reconcile the two.
- **Alone, she doubts.** As a thought: "But what if I wasn't the Prima Donna?" (43:56). Her mood drops in steps to sitting on the floor, and then she pulls herself up.
- **She breaks her own dark moods with a joke.** After the monologue she stages a prank and ends it with "Hehe, just messing with you." (18:09), saying she worried she had brought the mood down.
- **Her way out of a moment is to go and tidy.** Three times she leaves a conversation to clear a table or see to things backstage (19:44, 34:34, 48:26).
- **She decides from ownership.** "I wrote those tickets, so I get to say whose counts" (33:57). She is gentle with a friend who drifted away and hard on strangers who traded her tickets.
- **The story ends in relief and mischief, not a speech.** "I felt so much more relaxed out there than usual." (56:25). Then she threatens, as a joke, to play her friends' own singing over the theatre speakers.

Two gifts change hands in the quest, and they are easy to confuse: she gives the Traveler a notebook with handwritten tickets inside, and the Traveler's friends give her the phonograph.

## What this suggests for the companion

This section is interpretation.

- **Collar.** Version 1 is the default on the evidence. Version 2 belongs to one story moment.
- **Form.** The two-legged model on disk matches every in-game scene. The tailed form would be a second body and outfit, not a swap.
- **Props.** These videos give no reason to bring any of the six props in. Her official idles that use four of them were not seen here, so that question stays with the behaviour set.
- **Idle rhythm.** Mostly held poses with an occasional quick gesture, not continuous motion. The footage shows no breathing, so a breathing idle would be an addition of ours.
- **Seated idles with footage behind them:** hands in the lap, arms folded, one hand resting on the pendant, head on a fist, head bowed with eyes closed for a second or two on a sigh, a closed-eye smile. Her feet stay flat and her knees together.
- **No sleeping or lying pose exists in this footage.** Two that analysts proposed were misreadings.
- **Standing and wandering:** hand at the waist, hands on hips turned partly away, slow narrow steps, a quick upper-body turn toward something.
- **Rare beats:** a raised finger, an open palm, a twirl with the hair sweeping wide, arms opening as if on stage.
- **Face.** A blink of about a quarter of a second every 3 to 6 seconds, plus a closed-eye smile held 1 to 2.5 seconds as a separate, frequent expression. Steady gaze. Only the left eye needs to read.
- **Hair on a chair.** In the game it stays in front of the backrest, rests on the seat and spills over the edge, and the tails hang down the front. That is a reference for the open question about her hair and tails against the chair.
- **Sway.** There are two looks to choose between: hair that hangs heavy and still, as in most game shots, and hair that drifts as if under water.
- **Listening.** Hearing is her strongest trait. For a silent companion that points to poses of attending to sound: a tilted head, eyes closed, a hand at the ear.
- **A sound before the motion.** Her habit of sighing or chuckling before a line could become a small exhale or shoulder movement before a gesture.

## What the reviewers changed

- **"Asleep in a chair for 6 seconds" was wrong.** Her eye is shut for about a second and then open and downcast for the rest of the shot, with a blink. It had been proposed as an idle for long inactivity. Three checks agree; one reviewer had confirmed the analyst and was wrong.
- **"Sits with her legs crossed" was wrong.** Her shins are parallel and both feet are on the floor. All four checks agree.
- **"Lying curled on her side" was a misreading.** It is the knee-hug sit seen from directly above.
- **Blink length was understated.** One analyst gave 9 frames and one reviewer 10. Two reviewers counting every frame, and a fresh count for this record, give 14 to 20, typically 16.
- **"Near-frozen for 7 seconds" at the table was wrong.** The shot contains a 2-second bowed head with closed eyes and a blink.
- **"A turn of 1.4 seconds" was three beats:** a fast entry, a second standing, and a turn of about half a second.
- **The eye on "Fine..." reopens slowly,** over 0.4 to 0.5 s, not in 5 frames. Two reviewers had measured 9 frames; a third, a fresh count and the method audit agree on the longer figure. The gesture with it is a dismissive wave on a sigh, not a hair flick.
- **One word in a quote was wrong.** A line recorded with "she'd" reads "he'd" on screen, so the "world-famous celebrity" she speaks of is the Traveler. Three speech recognisers had all heard "she'd".
- **Several readings of her character were cut or narrowed** because they rested on one moment or on someone else's remark: that tidying up is a reflex, that she "tests what words are worth", that she manages her public image deliberately.
- **The pendant change was narrowed** from "between two scenes" to a window of 53:14 to 55:41.
- **One doubt was removed.** YouTube's captions had a different lyric from the on-screen subtitle in the cutscene. The local speech recogniser and both listening models heard the subtitle's version.
- **Reviewer claims that were not adopted:** that her hair passes through chair backs (two other checks disagree); that the weapon orb appears (it is the lozenge); and one reviewer's later timing for the eye opening at the end of v2 (two others confirm the analyst).
- **Added by reviewers:** where her hair and tails go when she sits, the hearing thread in her speech, her habit of leaving to tidy, the leg marking, everything about her voice, and five-way agreement on the pendant.
