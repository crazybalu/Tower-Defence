(
// Import a mono/stereo PCM WAV as samples/input.wav; include it in request.files.
var sample = thisProcess.nowExecutingPath.dirname +/+ "../samples/input.wav";
var def = SynthDef(\portableSample, { Out.ar(0, PlayBuf.ar(2, 0, BufRateScale.kr(0), doneAction:2) * 0.5) });
Score([
  [0, [\d_recv, def.asBytes]],
  [0, [\b_allocRead, 0, sample]],
  [0.01, [\s_new, \portableSample, 1000, 0, 0]]
])
)
