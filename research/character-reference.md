# Who is Vodyanitsa, and what is her official look and personality?

Research for issue #17 of the wayfinder map. Facts only; no decision is made here. The result feeds the behaviour set and the collar choice.
Researched 2026-11-30. Nothing below is from memory: every fact was fetched from the source named next to it.

## How the sources were reached

- **Official HoYoWiki entry** (HoYoverse's own wiki on HoYoLAB): page https://wiki.hoyolab.com/pc/genshin/entry/11702?lang=en-us . The page is rendered by script, so a plain fetch of it returns only a greeting. The same entry was read from the wiki's own public data endpoint, `https://sg-wiki-api-static.hoyolab.com/hoyowiki/genshin/wapi/entry_page?entry_page_id=11702` (request header `x-rpc-language: en-us`; `zh-cn` for the Chinese copy). Everything cited as "HoYoWiki" below comes from that entry: profile, talent text, character details, character stories, voice-overs, gallery (original-outfit art and two idle-animation GIFs) and media list.
- **Official HoYoLAB posts by the "Genshin Impact Official" account** (flagged official by HoYoLAB; read through HoYoLAB's public post endpoint). Posts used: 46345084 (character announcement) and 46691872 (skill showcase). Other official posts about her (46701251 trade notice, 46850514 handwritten reply) carry only images, which were not read.
- **Official GIFs from the HoYoWiki entry** (idle animations 1 and 2, the burst animation, the original-outfit art) were downloaded temporarily outside the repo and looked at frame by frame. Descriptions of what they show are my own reading of official footage; they are labelled "observed" below. No file from them is in the repository.
- **Not reachable:** the genshin.hoyoverse.com news pages (teaser, trailer, skill showcase, 7.1 update details) return only a page title to a plain fetch, and the news content API refused every request tried. YouTube teaser and trailer pages returned no description or transcript. Fandom, Honey Impact and Icy Veins returned HTTP 402 or 403. So no teaser or trailer transcript was read, and no fan wiki was read at all. The only secondary source actually read is one fan-written HoYoLAB post (below).

## Name check

- She exists under this name. English name Vodyanitsa; Chinese name 沃雅妮莎 (confirmed, the same entry in the `zh-cn` copy); Chinese title 幽歌萦渊. Source: HoYoWiki (English and zh-cn copies of entry 11702).
- Her HoYoWiki entry header says: "Prima Donna of the Korolevskiy Troupe and a Water Imp who has parted from her kin." Source: https://wiki.hoyolab.com/pc/genshin/entry/11702?lang=en-us

## Profile (first-party)

| Field | Value | Source |
|---|---|---|
| Title | Lingering Siren-Song | HoYoWiki; official post https://www.hoyolab.com/article/46345084 |
| Vision (element) | Hydro | HoYoWiki; official post 46345084 |
| Weapon type | Catalyst | HoYoWiki filter data for the entry (`character_weapon: Catalyst`) |
| Region | Snezhnaya | HoYoWiki filter data (`character_region: Snezhnaya`) |
| Rarity | 5-star | HoYoWiki filter data |
| Affiliation | Korolevskiy Troupe (she is its Prima Donna) | HoYoWiki; official post 46345084 |
| Constellation | Piscicula Aurea (zh: 金鳍座) | HoYoWiki; official post 46345084 |
| Birthday | 29 March | HoYoWiki |
| Voice actors | EN Suzie Yeung, CN 苏婉 (Su Wan), JP 伊藤かな恵 (Ito Kanae), KR 김예령 (Kim Ye-ryeong) | HoYoWiki |
| Released | Version 7.1; her event wish "Surging Ballad" opens after the 7.1 update on September 23 | HoYoWiki ("Version Released 7.1"); official post https://www.hoyolab.com/article/46691872 |
| Special dish | Iridescent Aria | HoYoWiki |

Role in the game (HoYoWiki talent text, https://wiki.hoyolab.com/pc/genshin/entry/11702?lang=en-us):
- Her Elemental Skill "Rechitativ: Sonorous Dawn" "reveals her true Water Imp form", deals area Hydro damage and starts the "Song of Ages Past" effect, during which she "summons the ancient Horn of Spring's Call" that periodically darts at an opponent; hits lower the target's Hydro and Cryo resistance, and the active party member gains interruption resistance and periodic healing based on her Max HP. That makes her a healer and debuffer/support, not a damage dealer.
- Her Burst is "Koda: Sink With Thee", a song of the Water Imps that "lures its listeners to their doom", area Hydro damage.
- Holding the Skill outside combat turns her into her "true Water Imp form" and lets her swim for up to 10 seconds, and as a Water Imp she can move across the water's surface.
- Passive "Heartless Siren Song": "As the Prima Donna of the Korolevskiy Troupe, Vodyanitsa sings in person in place of playing an instrument."
- Normal attack is named "Psyshkhwe Arietta" and "sings an ancient song of the Water Imps".

## Who she is (first-party)

- A Water Imp, an aquatic species in Snezhnaya. "Character Details" text: long ago Water Imps lived all over the city; some sang on stages, others hummed in streets, and others lured passers-by to the water's edge with haunting songs, then leapt up, splashed them and vanished "giggling" with a flick of the tail. Source: HoYoWiki Character Details; the same text is in the official post https://www.hoyolab.com/article/46345084
- Most Water Imps have since left Snezhnaya's city; she stayed and kept performing at the Korolevskiy Theater, and nobody dares ask her why "unless they were prepared to never secure another interview" with her. Source: same two pages.
- Her stated reason, in voice-over "More About Vodyanitsa: III": the city would be saddened if it could no longer hear Water Imp songs, so she stayed "to prevent sadness all around". Source: HoYoWiki Voice-Over.
- Her rule for staying (voice-overs IV and V): when she feels like going home she finds ten people in Snezhnaya and checks whether at least one truly likes her singing; so far she has always found one. Source: HoYoWiki Voice-Over.
- In Character Story 4 she announces that the theater's seven-day performance "will go on as scheduled" after the other Water Imps left, and says she has "far more songs in me than seven days could ever hold". Source: HoYoWiki Character Story 4 (unlocks at Friendship Lv. 5, needs quest "Wraith's Nocturne").
- Character Story 5 describes her as unwilling to be treated as a status object: she distrusts fans who use her tickets and letters for prestige ("They no longer wish to love me as I am"), yet decides to stay "for them, too". Source: HoYoWiki Character Story 5.
- Her parents were renowned Water Imp singers; as a child she watched their intimate performances from a window. Story 2 gives her mother's advice: "think only of how to sing the next song well". Source: HoYoWiki Character Story 2.
- Story 3 shows her as a wanderer who preferred singing in odd places (riverbank, a half-built railway station, fields) over proper stages, who "listened, cheered, waited for her turn, and clapped along for everyone else", and whose choice of venue "could give the occasional passerby quite a fright". Source: HoYoWiki Character Story 3.

## Personality and mannerisms, as the official text shows them

All from HoYoWiki Voice-Over unless stated (https://wiki.hoyolab.com/pc/genshin/entry/11702?lang=en-us).

- **Playful, teasing, mischievous.** Greeting: she is "the best singer in the entire Korolevskiy Troupe" and points at her ears. Evening line: she invites you to swim and jokes about drowning people ("I'm not THAT kind of Water Imp! But I can do that if you want!"). "About Odette": she hides backstage to jump out and scare Odette, and keeps trying though it has never worked. A Domovoy joke she has to keep to herself because Odette will glare. The Burst's description text has another Domovoy joke ("too short to go over the ship's railing"). Fontaine story: she let a rescue swimmer think she was drowning, flicked her tail and watched from a distance, "pretty hilarious".
- **Confident, a little vain about her voice and tail.** Good Morning: she has finished vocal warm-ups and her "singing voice really carries". Skill voice line: "Heehee, look at my fish tail!" The tail-care excerpt dotes on her tail and wishes to bathe in Fontaine's water every day. (Character story "A Few Rules for Keeping Your Tail in Good Condition", unlocks at Friendship Lv. 4.)
- **Singer's routine.** Rehearses and does vocal warm-ups every morning (Good Morning, Good Night); skips rehearsing near locals and animals so as not to disturb them ("Chat: Practice"); keeps her throat in mind (sucks a throat lozenge before going on stage, Vision story; "my poor voice is so tired" at lunch).
- **Needs water.** "Chat: Passing the Time": she has been on dry land too long, her skin is getting dry, she needs "some underwater time". Rain line: "Perfect for some underwater relaxation"; after the rain she is disappointed it stopped. Desert line: hot and dry, "Get me back to the water". Snow line is unimpressed ("a clean aesthetic"). Favourite food: anything sweet and cold, like ice cream; dislikes food with no moisture.
- **Eavesdrops and listens.** "Chat: Hearing": she thinks she hears someone whispering and wants to listen in. Hobbies: drifts in water with eyes closed and listens to fish, whales, bubbles, fishermen, children, ships. Troubles: dislikes "sounds laden with too much meaning". Water Imps have exceptionally good hearing; she says she can tell lies from a heartbeat. (Voice-overs: Hobbies, Troubles, More About V.)
- **Dry, sceptical about her own legend.** She says Snezhnayan Water Imps are "just ordinary people living ordinary lives" and not sailor-luring myths. She treats her Vision as jewellery she has little use for; she cares more about "the gaze of my audience". ("More About Vodyanitsa: II", "About the Vision".)
- **Loyal and soft underneath.** Cares about the theater, her colleague Odette and her audience; her lullabies put Alyosha's puppies to sleep. (Voice-overs "About ..." lines.)
- Sample first-party quotes useful as flavour: "Ahem, ahem... Alright. Sounding good." (Ascension 1); "Whoo! Time to sing the whole night through!" (Ascension 6); "My ears are burning." (Joining Party I); "*clear throat* Mm, my vocal cords are all warmed up." (Joining Party III).

## Official outfit and look

- Her outfit is named **"Original Outfit - Surging Resonance"** in the HoYoWiki gallery. The caption says it is "said to draw inspiration from various cultural traditions related to the Water Imps", and to ask Miss Vodyanitsa for details "wait until she is taking a break from her performances". The gallery lists no other outfit. Source: HoYoWiki gallery, https://wiki.hoyolab.com/pc/genshin/entry/11702?lang=en-us
- Observed (official original-outfit art and the two idle GIFs on that entry, my reading): long dark teal hair, with the ends of the tails shading to a pinkish lilac; white flowers and a pearl-like ornament in the hair; fin-shaped ornaments beside the ears; white layered dress with sleeves and dark teal tail-like panels at the hem; sandals; bangs fall over one eye. In Water Imp form she has a long teal fish tail with sheer white fins and a silver-teal ornament on the tail.
- Secondary, but consistent with what was observed (fan-written HoYoLAB post by the user "Kakeru0301", dated 2026/09/27, https://www.hoyolab.com/article/46853338, "Vodyanitsa's Design Highlights"): palette leans to deep teal; fin-like shapes beside her ears, along the skirt and on the chest ornament; shell-like patterns on sleeve bows and chest; white flowers and pearls in the headdress; metal rings around neck, wrists and tail; a treble-clef-like symbol on the skirt and musical markings on the soles of her shoes; "the ornament at her chest resembles a microphone"; signature pose with one hand on her chest and one reaching up; her weapon is called Hymn of the Maelstrom and is compared to a Faberge egg (this is the author's reading, not an official statement).

## The collar pendant and the two versions

What could be settled:

- Observed in the official Burst animation GIF on the HoYoWiki entry (https://wiki.hoyolab.com/pc/genshin/entry/11702?lang=en-us, talent "Koda: Sink With Thee"; close-up of the chest at roughly 0.8 s): the chest pendant is a silver, finned frame around a glowing teal ring with a round, dark, grille-like centre, which reads as a small microphone head. This matches the model's first version (silver with a teal ring). In that shot the ring glows, so it may be an effect during the Burst.
- The official sources read never describe the pendant in words and never call it a microphone. The only text calling it microphone-like is the secondary fan post above.

What could not be settled:

- **Which version is her normal look: not confirmed from first-party text.** The standing idle GIFs are too small (506 px wide) to tell the two pendant versions apart; in them the chest ornament reads as pale silver-white with faint teal.
- **What the pale stained-glass version and the `Mic Change` switch correspond to: not found.** No first-party source read mentions an alternate pendant, a mic-change state, or a second outfit. Possible explanations (a Skill/Burst or Song of Ages Past state, a cutscene variant, an unreleased or alternate skin) are all unconfirmed guesses.

## The separate props

No first-party text read explains the prop list. What the official footage and text show:

- **Bubble and flying fish.** Observed in official Idle Animation 1 (HoYoWiki gallery): she starts standing, a small glowing flying fish drifts nearby, she transforms into her Water Imp form, sits on a large soap-bubble-like sphere, and makes small hand gestures toward the fish as if talking to it (the fan post reads this as "whispers to a fish"), then returns to her legged form standing. Secondary reading: fan post 46853338 says the same ("she sits on a bubble and whispers to a fish").
- **Hand mirror and powder puff.** Observed in official Idle Animation 2 (HoYoWiki gallery): standing, she holds a small hand mirror in one hand and a fluffy puff in the other, checks herself in the mirror, dabs her face or cheek with the puff, sweeps an arm out holding the mirror at arm's length, then lowers it and does a small turn. This is the first-party source for the mirror and puff props.
- **Large free-standing ornamental microphone:** no first-party description found. The skill text says she "summons the ancient Horn of Spring's Call" (HoYoWiki), but whether that is the microphone prop was not confirmed. A search-result snippet (Icy Veins, not fetched) says her skill "summons microphones"; unconfirmed.
- **Teal orb weapon:** she is a Catalyst user, and her HoYoWiki story text says she raised both hands and "the water-blue Vision" appeared in her grasp (Vision story). A secondary fan post names the weapon "Hymn of the Maelstrom" with a tear-shaped gem. Not confirmed first-party that the orb in her kit is that weapon.

## Idle animations in the game

Only two idle animations are published, both as GIFs on the official HoYoWiki entry (labelled "Idle Animation 1" and "Idle Animation 2", Original Outfit - Surging Resonance). These are the game's character-screen idles. In-world idles (standing idle on the map) were not found. Descriptions are my reading of the footage, frame by frame:

1. **Idle 1, "bubble and fish" (about 17 s):** stands neutral, hands folded low; a small glowing flying fish appears and she follows it with her eyes and smiles; she transforms into Water Imp form and perches on a big translucent bubble with her tail curling down, hair and sheer fins flowing as if underwater; she leans in and talks to the fish with small hand gestures, one hand held to her face once as if telling a secret; she ends by returning to the standing legged pose with arms loosely out.
2. **Idle 2, "mirror and powder" (about 15 s):** standing, holds a small shell-shaped hand mirror (right hand side of the image) and a powder puff; checks the mirror, tilts her head, dabs a cheek with the puff, holds the mirror out sideways with arm extended and looks at it, pats her face again, then drops the pose and does a small step and a gentle gesture.

Both match her voice-over character: playful and a little vain; water-themed; fond of the fish and bubbles.

## Unverified or secondary

- **Secondary (one fan post):** the Design Highlights post (https://www.hoyolab.com/article/46853338) is the only secondary source read. It rests the pendant-as-microphone reading, the neck/wrist/tail rings, the clef and sole markings, the pearls being "custom-made" (it attributes this to an "official interview", which was not found), and the weapon name Hymn of the Maelstrom.
- **Not confirmed anywhere read:** which pendant version is her normal look; what the stained-glass pendant or the `Mic Change` switch corresponds to; whether the large microphone prop is the "Horn of Spring's Call" or a Skill or Burst effect; what the bubble, mirror, powder puff and fish are called in official text.
- **Not fetched:** any teaser, trailer or skill-showcase script. The official teaser ("Vodyanitsa: A Song from the Heart", https://genshin.hoyoverse.com/en/news/detail/166159), character trailer ("Tonight, We Sink as One", https://www.youtube.com/watch?v=8Ty-Btue6OI) and skill showcase page (https://genshin.hoyoverse.com/m/en/news/detail/166110) exist (their titles and URLs come from search results and the HoYoWiki video list) but their content was not read.
- **In-game checks not possible:** how the pendant looks in the 3D character in game, in-world idle behaviour, and whether she has other outfits released after 2026-11-30 or not listed on the HoYoWiki gallery.
- **My own visual readings** (hair tips, outfit details, idle animation descriptions, pendant close-up) come from official GIFs of low resolution and are not text statements by HoYoverse.
- The HoYoWiki data endpoint is an internal-looking public URL; the human-readable page is https://wiki.hoyolab.com/pc/genshin/entry/11702?lang=en-us . The entry may be edited later.

## Sources

- HoYoWiki entry for Vodyanitsa: https://wiki.hoyolab.com/pc/genshin/entry/11702?lang=en-us (read via `https://sg-wiki-api-static.hoyolab.com/hoyowiki/genshin/wapi/entry_page?entry_page_id=11702`, English and zh-cn). Official.
- Official HoYoLAB post, "Fleet of Form, Sweet of Song" (character announcement, 2026-08-17): https://www.hoyolab.com/article/46345084
- Official HoYoLAB post, Character Skill Showcase "Lingering Siren-Song" Vodyanitsa: https://www.hoyolab.com/article/46691872
- Official GIFs hosted on the HoYoWiki entry (Idle Animation 1 and 2, Burst, original-outfit art), viewed locally and not copied into the repository.
- Secondary: HoYoLAB fan post "Vodyanitsa's Design Highlights" by "Kakeru0301": https://www.hoyolab.com/article/46853338
- Known to exist, content not read: https://genshin.hoyoverse.com/en/news/detail/166159 , https://genshin.hoyoverse.com/m/en/news/detail/166110 , https://www.youtube.com/watch?v=_8i1biMeuwA , https://www.youtube.com/watch?v=8Ty-Btue6OI
