# Recorded engine banks

Resources/PocketPet/EngineBanks/{i6,v12,v8} were rendered offline with Engine Simulator (MIT) through
Vangardo/engine-sim-unity-audio (commit 77080ca, MIT), built on Linux with clang
(`-fms-extensions -fdelayed-template-parsing`, `inline constexpr` in constants.h/units.h, a forced compat.h for `__forceinline`).

    bin/EngineAudioGenerator --preset Presets/<p>.mr --runtime-root ThirdParty/engine-sim-runtime --entry <node> \
      --name <id> --module-id <id> --sample-rate 48000 --idle-rpm N --rpm-points 7 --loads 0,1 --stabilize 0.75 \
      --capture 1.6 --start-crank 0.55 --start-catch 1.45 --start-settle 4.5 --force-idle-rpm N --rpms <list> --output out/<id>

- i6: pl_i6.mr (2JZ), entry t2jz, 850..5900
- v10: 10_lfa_v10.mr, entry lr_gue_v10, 1000..8900 (Phantom)
- f136: 08_ferrari_f136_v8.mr, entry f136_v8, 1000..8900 (Comet, 720S)
- coyote: 07_gm_ls.mr with redline 7500 / rev_limit 7600, 750..7400 (Mustang)
- ej25: 02_subaru_ej25_uh.mr, redline 6700 / limit 7000, 800..6700 (STI)
- vq: 04_60_degree_v6.mr, redline 7400 / limit 7600, 750..7400 (370Z)
- 10 rpm points, --stabilize 0.9 --capture 2.0. Run renders ONE AT A TIME: parallel runs share runtime files and produce the same engine.
- v8: pl_v8.mr (GM LS), entry ls_v8, 750..6100

EngineAudio.cs plays a bank when the car's EngineProfile names one (Bank = "i6" etc.), mapping the car's idle..redline onto
the bank's rpm range, crossfading neighbouring rpm loops and blending off/on throttle by gas. Other cars use EngineSynth.
