(
var def = SynthDef(\portableTone, { |freq=440| Out.ar(0, SinOsc.ar(freq, 0, 0.12) * EnvGen.kr(Env.perc(0.01, 0.3), doneAction:2) ! 2) });
var events = [[0, [\d_recv, def.asBytes]]];
[60, 64, 67, 72].do { |note, i| events = events.add([0.01+(i*0.4), [\s_new, \portableTone, 1000+i, 0, 0, \freq, note.midicps]]) };
Score(events)
)
