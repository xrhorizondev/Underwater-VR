# Underwater recording sources and implementation

Environmental bed: NOAA Fisheries, Passive Acoustics Branch, Gray's Reef National Marine Sanctuary, `Sdsc01-HourlySancSdCompiled-GRNMS-NOAA-PAGroup-26-amplified-soundscape-clip.mp3` (60 seconds). NOAA describes its spectrogram as snapping shrimp and fish chorusing. This is recorded underwater fauna, not shoreline waves or generated noise.
Source: https://www.fisheries.noaa.gov/national/science-data/sounds-ocean-environmental-and-anthropogenic
Download: https://www.fisheries.noaa.gov/s3/2023-04/Sdsc01-HourlySancSdCompiled-GRNMS-NOAA-PAGroup-26-amplified-soundscape-clip.mp3

Localized reef patches: NOAA Fisheries, Passive Acoustics Branch, `Alsp-snaps-NOAA-PAGroup-02-amplified-snapping-shrimp-clip.mp3` (5 seconds).
Source: https://www.fisheries.noaa.gov/national/science-data/sounds-ocean-fish-and-invertebrates
Download: https://www.fisheries.noaa.gov/s3/2023-04/Alsp-snaps-NOAA-PAGroup-02-amplified-snapping-shrimp-clip.mp3

Reuse: NOAA's published copyright policy permits distribution/copying unless otherwise noted. These two files credit NOAA PAGroup, with no separate third-party restriction shown. NOAA/Gray's Reef/Passive Acoustics Branch credit retained here. No endorsement is implied.
Policy: https://www.fisheries.noaa.gov/national/about-us/website-policies-and-disclaimers

Edits: mono 24 kHz, 90/150 Hz high-pass, 5/6.5 kHz low-pass, short edge fades. Unity Vorbis quality 0.7, normalization disabled. Original downloads retained here for reproducibility. No time stretching of bed or shrimp.

Distant blue whale: NOAA/PMEL Acoustics Program, Northeast Pacific blue whale, https://www.pmel.noaa.gov/acoustics/whales/sounds/sounds_nepblue.html ; source https://www.pmel.noaa.gov/acoustics/whales/sounds/whalewav/nepblue24s10x.wav . The source is ten-times speed at 8 kHz. First 8 seconds restored to natural speed by interpreting at 800 Hz, resampled to 24 kHz, 25–900 Hz band limited, faded. The ecosystem scheduler plays offshore excerpts in every habitat, alternating with the humpback recording described below. This is an artistic habitat selection, not a geographically documented ecosystem reconstruction.

Regulator and bubble recordings: "Under water sounds while scuba diving" by timsc (2015), CC0, https://freesound.org/people/timsc/sounds/274491/ ; public high-quality preview https://cdn.freesound.org/previews/274/274491_266678-hq.mp3 . Original author describes regulator inhalation and exhaled bubbles recorded on a Contour+2 underwater camera, with a brief passing boat later in the recording. Selected early excerpts: RegulatorCycle 0.1–48.1 s (48 seconds of original recording, no repeated four-second padding), bubble release 0.6–1.4 s; mono 24 kHz, high/low-pass, gain, fades, peak limit. Bubble emission follows a precomputed 20 Hz low-frequency energy envelope across the entire breathing track; this is an audio-energy approximation of exhalation and requires headset listening. Only the subtle water-displacement movement effects remain synthesized; they are not animal vocalizations.

Meta XR Audio 209.0.0 is embedded unchanged in Packages/com.meta.xr.sdk.audio (Unity 6000 compatible, Android ARM64 and Windows native plugins). Its own Oculus SDK license and third-party notices are included there. HRTF enabled on positional sources; air-room reflection simulation disabled; maximum spatial voices 16.

Runtime: bounded voices, world-fixed reef patches, recorded diffuse bed with 45–58 second random excerpts and three-second edge fades, brief 0.5–1.5 second gaps, randomized quiet intervals, offshore whale and dolphin calls, movement/proximity gating, audio-time-driven exhalation and rising bubble source. Reef details are chosen every 8–20 seconds with at most two overlapping; foreground animal calls have a separate three-voice budget and quiet gating. Breathing uses 48-second takes at 0.98–1.02 pitch with 0.4–1.2 second gaps. No music loaded by the soundscape. Suggested mix values are starting gains, not percentages that sum to a master mix. The ecosystem section below lists the current timing and spatial settings.

Validation entry point: Underwater.Editor.UnderwaterAudioValidation.Run. See Renders/UnderwaterAudio/Validation.txt after running it. Headset listening and Quest profiling remain mandatory before claiming final VR acceptance.


## Ecosystem spatial audio update

Additional recordings: NOAA Fisheries, Passive Acoustics Branch, Sounds in the Ocean collection. Bottlenose dolphin (Tursiops truncatus) clicks, buzzes and whistles: `Tutr-multisound-NOAA-PAGroup-03-bottlenose-dolphin-clip.mp3`; humpback whale song: `Meno-song-NOAA-PAGroup-13-humpback-clip.mp3`. Source: https://www.fisheries.noaa.gov/national/science-data/sounds-ocean-mammals . Recorded red grouper (Epinephelus morio) pulses: `Epmo-pulses-NOAA-PAGroup-01-red-grouper-clip.mp3`; source: https://www.fisheries.noaa.gov/national/science-data/sounds-ocean-fish-and-invertebrates . NOAA PAGroup credit retained; no endorsement implied. These NOAA-credited files have no separate third-party restriction shown. Original downloads retained alongside this document. Mixed-species habitat placement is artistic sound design, not a claim that these recordings document this exact ecosystem.

New assets are mono 24 kHz PCM masters, imported as Vorbis. No generated animal vocalizations, added echo or surface waves. Dolphin filtering retains 250–10,500 Hz, loudness target -20 LUFS / -3 dBTP. Humpback retains 25–1,500 Hz, -23 LUFS / -4 dBTP. Grouper retains 70–2,200 Hz, -25 LUFS / -5 dBTP. Short fades on file edges; runtime fades apply to randomized excerpts. Natural playback pitch varies only 0.98–1.02.

Whale call starts are scheduled 30–90 seconds apart, with 12–20-second excerpts alternating between natural-speed blue whale and humpback recordings. Quiet periods, menu use and the shared call budget can postpone a start. Calls are audible in every habitat, independent of visible animals. Offshore positions are 75–145 horizontal metres away, beyond the reef corridor, between Y=-65 and -5. Distant dolphins use different bearings at 38–85 metres and Y=-65 to 4, with 35–75-second spacing. Neither source follows the listener during a call.

Nearby dolphins use a positional AudioSource on the actor itself: 32-metre audible radius, 0.48 peak source gain, 3–5.5-second excerpts, 7–18-second gaps after calls. They retain actual movement and animations. Separate displacement voices follow nearby animal/school positions at subtle 0.065 gain, with a maximum of two voices. They are filtered water movement sound design, never animal speech or calls.

Reef detail uses recorded shrimp, fish chorusing and grouper pulses, world-fixed around the nearest reef at varied depths. At most two reef details and three foreground animal calls overlap. New call starts have 2.5–5-second separation; occasional 6–12-second quiet periods fade existing calls and suppress new ones. Smooth custom attenuation, distance-dependent low-pass filtering, Meta HRTF, zero reverb send and disabled room reflections provide direction and distance without exaggerated echo. Soundscape randomness is separate from Unity's gameplay random state.

The old ReefWaterAmbience surface-like swell clip is explicitly disconnected from saved AudioSources at startup; recognized surface-wave clip names are also rejected. The active environmental bed is the recorded Gray's Reef hydrophone fauna. Legacy synthesized dolphin, fish and whale assets are not used by the ecosystem scheduler.

Rebuild the four new assets with Tools/NaturalAudio/PrepareEcosystemAudio.ps1. Unity validation now checks all eight recordings, offshore positions in every habitat, dolphin attachment/filtering, smooth attenuation, surface-wave removal, quiet gating and unchanged gameplay RNG. Headset listening remains necessary for subjective balance and localization.

Distant dolphin detail uses a separate Atlantic spotted dolphin recording, NOAA Passive Acoustics Branch `Stfr-Multisound-NOAA-PAGroup-01-atlantic-spotted-dolphin-clip.mp3`, from the same NOAA mammals collection: https://www.fisheries.noaa.gov/national/science-data/sounds-ocean-mammals . Mono 24 kHz, 250–9,000 Hz, -22 LUFS / -4 dBTP, edge fades. This is separate from the near bottlenose recording to avoid simultaneous duplicate whistles. Validation covers eight recorded assets in total.
