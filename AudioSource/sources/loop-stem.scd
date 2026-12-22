(
// Render each stem independently with duration=2, seed=123 and identical profile.
// Exact loop bounds: frames [0, 96000) at 48kHz. Percussive envelopes end before boundary.
var def = SynthDef(\portableBeat, { Out.ar(0, SinOsc.ar(80, 0, 0.15) * EnvGen.kr(Env.perc(0.001, 0.1), doneAction:2) ! 2) });
var events = [[0, [\d_recv, def.asBytes]]];
4.do { |i| events=events.add([0.01+(i*0.5), [\s_new, \portableBeat, 1000+i, 0, 0]]) };
Score(events)
)
