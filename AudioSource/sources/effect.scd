(
// Effect is self-contained; no synthdefs left behind by another server are used.
var def = SynthDef(\portableEcho, { var dry = SinOsc.ar(220, 0, 0.1) * EnvGen.kr(Env.perc(0.01, 0.2)); Out.ar(0, (dry + CombC.ar(dry, 0.5, 0.3, 1.0)) ! 2) });
Score([[0, [\d_recv, def.asBytes]], [0.01, [\s_new, \portableEcho, 1000, 0, 0]], [1.99, [\n_free, 1000]]])
)
