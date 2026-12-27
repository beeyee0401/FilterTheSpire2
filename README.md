Filter the Spire 2 is a mod for Slay the Spire 2 to find vanilla seeds with specific criteria.
This mod will mainly support the beta branch of Slay the Spire 2 while it's in Early Access.

The Steam workshop page is more likely to be accurate: https://steamcommunity.com/sharedfiles/filedetails/?id=3747984471

# Before you start
1. This mod is primarily supporting the beta branch at this time, in the future I may separate releases, but for now, mostly supporting Beta
2. Filter the Spire is unfinished. I want to add more filters and fix any bugs that may come up.
3. Dependent on [BaseLib](https://github.com/Alchyr/BaseLib-StS2)
4. This mod assumes ALL available unlocks are finished. If you don't have a relic unlocked, it changes the entire list for RNG. Possibly looking to adjust this to look at your current unlocks, but it's simpler to not have to check the logic as a first release
5. Does not support multiplayer
6. Many relics have conditional mid-run checks to see if they can spawn, this mod assumes you meet them, because this mod will not choose your path or know your deck at the time the relic would appear.
    - For example, Nonupeipe only adds Beautiful Bracelet to the pool if you have at least 4 cards to enchant with Swift, this mod assumes that you will. The settings show what a relic needs when you point at it or pick it
    - Those conditions also change what the rest of that pool offers. So for an ancient's other relics, the mod checks every combination of its conditions being met or not, and only keeps seeds that offer your relic in all of them. This finds fewer seeds for some relics (up to about 3x fewer for Nonupeipe's and Tanx's), and none fewer for others (e.g. Pael's Wing or Growth, Very Hot Cocoa).
7. English support only so far

# Elite relic filters
These choose the relics your first three elites drop, in order. Unlike the first game, an elite's relic rarity is rolled on the same random stream as every fight's gold, potion and cards, so the drop depends on how many fights you win first. That's why each elite also asks for the number of fights before it: take exactly that many and the elite drops the relic you chose.

- Fights from ? rooms count. Skipping a reward doesn't matter.
- A treasure chest on the way changes the drop too, so turn on the chest option for that elite if you'll open one. The seed then works wherever the chest comes among those fights.
- Rerolling a card reward, or an event that gives a random card or potion, can still change the drop. So can getting relics from anywhere else.
- If your Neow relic gives cards, potions or relics, pick it in the Neow filter so it's counted.
- The mod assumes you take each elite's and chest's relic.
- If you don't want to plan the route, use the first common/uncommon/rare relic filters, which don't depend on the number of fights. Your character's own relics are the exception to watch: a chest opened first can change those.

<img width="1517" height="1225" alt="image" src="https://github.com/user-attachments/assets/0a4b09d6-bd86-49f9-bd0b-4992565a06e5" />

<img width="1580" height="1002" alt="image" src="https://github.com/user-attachments/assets/6f70614e-1f6b-42b1-b926-42e501ac53be" />


Installation instructions
1. If there isn't already a mods folder located at C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2 (or wherever your file path equivalent is), make one. I'd also highly recommend making a folder within the mods folder called `FilterTheSpire2`, which is where you should put all the related files. You will also need [BaseLib](https://github.com/Alchyr/BaseLib-StS2) installed to use this mod.
1. Put the latest release of this mod's .pck, .dll, and .json files in that folder.
1. Launch the game. Note that launching the game for the first time created new "modded" save folders, this is intentional and your unmodded saves have not been wiped.

To unify your saves, you can use the [UnifiedSavePath](https://www.nexusmods.com/slaythespire2/mods/6) mod or follow the steps below:
- In-game, while on the modded saves (having any mod loaded), change to profile B
- Copy saves over (while the game is still open). These are located at the following paths:
  - Windows - %appdata%\SlayTheSpire2\steam\your_steam_id\
  - MacOS - ~/Library/Application Support/SlayTheSpire2/steam/your_steam_id/
  - Linux - ~/.local/share/SlayTheSpire2/steam/your_steam_id/
- In-game, change to profile A
- start a run, just to make sure it saves across the next restart

# Picking relics

- Relics are picked by their image: click a relic setting to open the grid, and hover over a relic to read what it does.
- Common, uncommon, rare and shop relics have three buttons, for the 1st, 2nd and 3rd one you find.
- A 2nd or 3rd common, uncommon or rare relic only matches seeds where you get it no matter which chests, elites or events the relics come from. For your character's own relics only elites and events count, because chests never hold them. If you open a chest first, it can give you a different relic of that rarity before your character relic. A 2nd or 3rd relic is much rarer than a 1st relic, so those searches take longer, and picking several relics of the same rarity can take a very long time.
- Shop relics count one per shop you visit.

# Picking cards

- Card settings open the game's own Compendium screen, with its search, filters and sorting. It only lists the cards that setting can give you.
- Click a card to pick it, or right-click to enlarge it. Click the picked card again, or the **Any** button, to clear it.
- Cards you haven't come across yet are shown too, and you can pick them.

# GPU acceleration (experimental)

Off by default. Turn on **Use GPU acceleration** in the mod config (Performance section). When it is off, the original CPU-only search runs exactly as before.

When it is on, the search runs inside the game as usual, but seeds are first pre-filtered on the graphics card (CUDA, then OpenCL, via [ILGPU](https://github.com/m4rs-mt/ILGPU)), and every seed the GPU lets through is still checked by the same CPU filters. Results are the same; matching seeds are just found faster.

- Needs `ILGPU.dll` in the mod folder next to `FilterTheSpire2.dll` (the build copies it). The GPU code itself is compiled into `FilterTheSpire2.dll`; a `FilterTheSpire2.Gpu.dll` left by an older build is unused and can be deleted. Without `ILGPU.dll` the mod still loads and searches on the CPU.
- Only filters that have been ported to the GPU are sped up. So far:
  - **Neow's relic offer** (the relic picked in the Neow dropdown)
  - **the Act 2 / Act 3 ancients' relic offers** (Orobas, Pael, Tezcatara, Darv, Nonupeipe, Tanx, Vakuu). The GPU checks what the ancient would offer; whether that ancient actually appears in the act is still checked on the CPU.
  - **Act 1 location, Act 1 boss and Act 1 first event**
  - **Neow follow-ups**: New Leaf / Leafy Poultice / Arcane Scroll cards, Kaleidoscope / Lead Paperweight / Lost Coffer card rewards, Lost Coffer and Phial Holster potions, capsule relics, and Neow's Bones (its two relics and its curse). Up to five of these at once.
  - **the first, second and third common, uncommon, rare and shop relic** (up to four relics at once; the CPU checks the rest)

  Not yet on the GPU: an ancient picked with relic set to Any, and bosses and events past Act 1. With no ported filter set, the GPU option just runs the CPU search.
- Every GPU search first checks each GPU filter against the mod's normal CPU filter on about sixteen thousand random seeds; a filter that disagrees is left to the CPU for that search (logged). On the first GPU search of a session the mod also checks the GPU against the game's own code on a few thousand seeds. If anything disagrees (for example after a game patch), or if no usable GPU is found, it uses the CPU search and writes the reason to the game log. The search overlay shows which one is running.
- `FTS2_GPU` environment variable (optional): `cuda`, `opencl`, `cpu` (ILGPU's CPU emulator, for testing only) or `off`.
- Code: `FilterTheSpire2.Gpu/` (kernels; no game dependency, tests in `FilterTheSpire2.Gpu.Tests/` run without the game or a GPU) and `FilterTheSpire2/Code/SeedSearcher/GpuSearch/` (the in-game side). The GPU approach is adapted from [StS2-Multiplayer-Seed-Finder](https://github.com/AlejandroGA-GHUB/StS2-Multiplayer-Seed-Finder) (MIT).
