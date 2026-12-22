(
// 山海灵阵 — bgm_battle：战斗主循环
// 105 BPM，16 小节（64 拍）≈ 36.5714s，D 羽调式五声（D F G A C）
// 编制：大鼓/小鼓/沙锤 + 古筝固定音型 + 笛子旋律 + 灵幻电子铺底/钟磬泛音
// 编曲保证所有乐句在循环边界前自然收束，首尾可无缝循环。
var events, add, nid, b, loopDur, chords, toneSets, p1, p2, m1, m2, m3, playMel, bpm;
var master, dagu, xiaogu, shaker, zheng, dizi, pad, bell, gong, riser;

events = [];
nid = 1000;
bpm = 105.0;
b = 60.0 / bpm;
loopDur = 64.0 * b;

// ---------- 总线主控：软饱和保护，确保不削波 ----------
master = SynthDef(\shBgmBattleMaster, { |bus=16, gain=1.45|
	var sig = In.ar(bus, 2);
	sig = (sig * gain).tanh;
	Out.ar(0, sig * 0.94);
});

// 大鼓
dagu = SynthDef(\shDagu, { |out=16, amp=0.42, freq=94|
	var env, body, skin, noise, sig;
	env = EnvGen.kr(Env.perc(0.004, 0.36, 1, -4), doneAction: 2);
	body = SinOsc.ar(freq * (1 + (1.1 * EnvGen.kr(Env([0, 1, 0], [0.006, 0.11], [-8, -5])))), 0, 1);
	skin = SinOsc.ar(freq * 1.52 * (1 + (0.4 * EnvGen.kr(Env([0, 1, 0], [0.004, 0.05])))), 0, 0.35);
	noise = BPF.ar(WhiteNoise.ar(0.8), 1300, 1.1) * EnvGen.kr(Env.perc(0.001, 0.028));
	sig = ((body + skin) * env) + (noise * 0.55);
	Out.ar(out, sig * amp);
});

// 小鼓（堂鼓鼓边）
xiaogu = SynthDef(\shXiaogu, { |out=16, amp=0.24, pan= -0.15, tone=1.0|
	var env, noise, body, sig;
	env = EnvGen.kr(Env.perc(0.001, 0.11, 1, -5), doneAction: 2);
	noise = BPF.ar(WhiteNoise.ar(1), 2100 * tone, 1.4) * 1.6;
	body = SinOsc.ar(190 * tone * (1 + (0.5 * EnvGen.kr(Env.perc(0.002, 0.03)))), 0, 0.6);
	sig = (noise + body) * env;
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 沙锤（碎拍）
shaker = SynthDef(\shShaker, { |out=16, amp=0.06, pan=0.0, decay=0.045|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -3), doneAction: 2);
	sig = HPF.ar(WhiteNoise.ar(1), 6500) * 0.7;
	Out.ar(out, Pan2.ar(sig * env * amp, pan));
});

// 古筝（加法合成拨弦：六泛音 + 拨片噪声 + 按音揉弦）
zheng = SynthDef(\shZheng, { |out=16, freq=293.66, amp=0.17, pan=0.0, dur=1.0, bright=1.0|
	var bend, pluck, tone, sig;
	bend = 1 + (0.012 * EnvGen.kr(Env([0, 1, 0], [0.03, 0.22], [2, -3])));
	tone = Mix.new(Array.fill(6, { |k|
		var kk, f, a, d;
		kk = k + 1;
		f = freq * kk * (1 + (0.00045 * kk * kk)) * bend;
		a = 1 / (1 + (kk * 0.85));
		a = a * (1 + (0.15 * bright * (k % 2)));
		d = dur / (1 + (k * 0.32));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.0015, d, 1, -4))
	}));
	pluck = BPF.ar(WhiteNoise.ar(1), freq * 3.2, 0.9) * EnvGen.kr(Env.perc(0.0008, 0.018));
	sig = (tone * 0.55) + (pluck * 0.35 * bright);
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 笛子（气声 + 二三次谐波 + 延迟揉音 + 起音滑上）
dizi = SynthDef(\shDizi, { |out=16, freq=587.33, amp=0.15, pan=0.12, dur=1.0, vib=5.2|
	var env, scoop, vibrato, f, tone, breath, sig;
	env = EnvGen.kr(Env.linen(0.045, dur * 0.62, dur * 0.36, 1, -3), doneAction: 2);
	scoop = 1 + (0.018 * EnvGen.kr(Env([0, 1, 0], [0.035, 0.075], [2, -2])));
	vibrato = 1 + (0.006 * EnvGen.kr(Env.linen(dur * 0.3, dur * 0.4, dur * 0.3)) * SinOsc.kr(vib, 0));
	f = freq * scoop * vibrato;
	tone = SinOsc.ar(f, 0, 0.62)
		+ (SinOsc.ar(f * 2, 0, 0.16) * (0.7 + (0.3 * SinOsc.kr(vib * 0.5, 0))))
		+ SinOsc.ar(f * 3, 0, 0.045);
	breath = (BPF.ar(WhiteNoise.ar(1), freq * 2, 1.8) * 0.35) + (HPF.ar(WhiteNoise.ar(0.3), 5000) * 0.6);
	sig = (tone + (breath * 0.4)) * env;
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 灵幻铺底（左右失谐锯齿 + 低八度正弦，慢起慢收）
pad = SynthDef(\shPad, { |out=16, freq=146.83, amp=0.42, dur=4.0, cutoff=1000|
	var env, l, r, sigl, sigr;
	env = EnvGen.kr(Env.linen(dur * 0.28, dur * 0.40, dur * 0.32, 1, -3), doneAction: 2);
	l = Saw.ar(freq * 0.996, 0.35) + Saw.ar(freq * 1.004, 0.25) + Saw.ar(freq * 2.002, 0.12) + SinOsc.ar(freq * 0.5, 0, 0.3);
	r = Saw.ar(freq * 0.997, 0.35) + Saw.ar(freq * 1.005, 0.25) + Saw.ar(freq * 1.998, 0.12) + SinOsc.ar(freq * 0.5, 0, 0.3);
	sigl = LPF.ar(l, cutoff) * env * amp * 0.22;
	sigr = LPF.ar(r, cutoff) * env * amp * 0.22;
	Out.ar(out, [sigl, sigr]);
});

// 灵幻电子钟磬（FM）
bell = SynthDef(\shBell, { |out=16, freq=1174.66, amp=0.045, pan=0.0, decay=0.4, ratio=2.01, index=1.4|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.001, decay * 0.35, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 1) * env;
	sig = sig + (SinOsc.ar(freq * 2.0, 0, 0.25) * EnvGen.kr(Env.perc(0.002, decay * 0.5, 1, -5)));
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 铜锣（段落重音，非谐泛音列）
gong = SynthDef(\shGong, { |out=16, freq=92, amp=0.2, dur=2.2, pan=0.0|
	var ratios, sig, air;
	ratios = [1, 1.48, 2.02, 2.74, 3.36, 4.18, 5.43, 6.71];
	sig = Mix.new(Array.fill(8, { |k|
		var f, a, d;
		f = freq * ratios[k];
		a = 1 / (1 + (k * 0.75));
		d = dur * (1 - (k * 0.085));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.006 + (k * 0.004), d, 1, -4))
	}));
	air = BPF.ar(WhiteNoise.ar(1), freq * 10.5, 1.2) * EnvGen.kr(Env.perc(0.004, 0.28, 1, -5));
	sig = (sig * 0.36) + (air * 0.5);
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 升腾噪声扫频（段落过渡）
riser = SynthDef(\shRiser, { |out=16, amp=0.13, dur=1.14, pan=0.0|
	var env, sweep, noise, tone, sig;
	env = EnvGen.kr(Env.linen(dur * 0.62, dur * 0.08, dur * 0.30, 1, 3), doneAction: 2);
	sweep = EnvGen.kr(Env([350, 5200], [dur * 0.95], [3]));
	noise = BPF.ar(WhiteNoise.ar(1), sweep, 2.5) * 2.0;
	tone = SinOsc.ar(EnvGen.kr(Env([180, 720], [dur * 0.9], [3])), 0, 0.3);
	sig = ((noise * 0.6) + tone) * env;
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 注册全部 SynthDef
[master, dagu, xiaogu, shaker, zheng, dizi, pad, bell, gong, riser].do { |d|
	events = events.add([0, [\d_recv, d.asBytes]]);
};

// 主控在 0.001s 启动，所有乐器从 0.005s 起
events = events.add([0.001, [\s_new, \shBgmBattleMaster, 9999, 0, 0, \bus, 16, \gain, 1.45]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// ---------- 和声与音高材料 ----------
// 两小节一换：D → C → F → G，循环两遍
chords = [
	[73.42, 110.0, 146.83, 174.61, 261.63],   // D: D2 A2 D3 F3 C4
	[65.41, 98.0, 130.81, 196.0, 220.0],      // C: C2 G2 C3 G3 A3
	[87.31, 130.81, 174.61, 220.0, 261.63],   // F: F2 C3 F3 A3 C4
	[98.0, 146.83, 196.0, 220.0, 261.63]      // G: G2 D3 G3 A3 C4
];
toneSets = [
	[62, 65, 69, 72, 74, 77, 81, 84],  // D 五声：D4 F4 A4 C5 D5 F5 A5 C6
	[60, 62, 67, 69, 72, 74, 79, 81],  // C 五声：C4 D4 G4 A4 C5 D5 G5 A5
	[65, 67, 69, 72, 74, 77, 79, 81],  // F 五声：F4 G4 A4 C5 D5 F5 G5 A5
	[67, 69, 72, 74, 79, 81, 84, 86]   // G 五声：G4 A4 C5 D5 G5 A5 C6 D6
];
// 古筝固定音型（16 分音符网格）：[步进, 音级索引]
p1 = [[0, 0], [2, 2], [3, 3], [4, 4], [6, 3], [7, 2], [8, 1], [10, 2], [11, 3], [12, 4], [14, 5], [15, 4]];
p2 = [[0, 4], [2, 3], [3, 2], [4, 1], [6, 2], [7, 3], [8, 4], [10, 5], [11, 4], [12, 3], [14, 2], [15, 1]];

// 笛子旋律：[拍偏移, MIDI 音高, 时值（拍）]
m1 = [
	[0.0, 69, 0.75], [0.75, 72, 0.25], [1.0, 74, 1.5], [2.5, 77, 0.5], [3.0, 74, 0.9],
	[4.0, 72, 0.75], [4.75, 69, 0.75], [5.5, 67, 0.5], [6.0, 69, 0.75], [6.75, 72, 0.25], [7.0, 74, 0.9],
	[8.0, 77, 0.75], [8.75, 79, 0.25], [9.0, 81, 1.5], [10.5, 79, 0.5], [11.0, 77, 0.9],
	[12.0, 74, 0.75], [12.75, 72, 0.25], [13.0, 74, 0.5], [13.5, 77, 0.5], [14.0, 74, 1.7]
];
m2 = [
	[0.0, 81, 0.75], [0.75, 79, 0.25], [1.0, 77, 1.0], [2.0, 74, 0.5], [2.5, 72, 0.5], [3.0, 74, 0.9],
	[4.0, 77, 0.5], [4.5, 79, 0.5], [5.0, 81, 1.0], [6.0, 79, 0.75], [6.75, 77, 0.25], [7.0, 74, 0.9],
	[8.0, 72, 0.75], [8.75, 74, 0.25], [9.0, 77, 0.75], [9.75, 79, 0.25], [10.0, 81, 1.0], [11.0, 84, 0.9],
	[12.0, 81, 0.5], [12.5, 79, 0.5], [13.0, 77, 0.5], [13.5, 74, 0.5], [14.0, 72, 0.5], [14.5, 74, 1.3]
];
m3 = [
	[0.0, 81, 0.5], [0.5, 79, 0.5], [1.0, 77, 0.5], [1.5, 74, 0.5], [2.0, 72, 0.4],
	[2.4, 74, 0.4], [2.8, 77, 0.45], [3.25, 79, 0.45], [3.7, 81, 0.5], [4.2, 79, 0.5],
	[4.7, 77, 0.5], [5.2, 74, 0.5], [5.7, 72, 0.4], [6.1, 74, 1.25]
];

// ---------- 1) 灵幻铺底：每两小节一次，最后一段提前收束 ----------
8.do { |i|
	var ci, t, ch, cut, sel;
	ci = i % 4;
	t = (i * 8 * b) + 0.005;
	ch = chords[ci];
	cut = [950, 1100, 1000, 1200][ci];
	sel = [0, 1, 2, 4];
	sel.do { |si|
		var pd = if (i == 7, { 3.6 }, { 4.0 });  // 末段收束，保证 36.0s 前归零
		add.value(t, \shPad, [\freq, ch[si], \amp, 0.42, \dur, pd, \cutoff, cut]);
	};
};

// ---------- 2) 古筝固定音型：16 小节，正拍重音带附点回声 ----------
16.do { |bi|
	var ci, pat, tones, t0;
	ci = ((bi / 2).floor.asInteger) % 4;
	pat = if (bi.even, { p1 }, { p2 });
	tones = toneSets[ci];
	t0 = bi * 4.0 * b;
	pat.do { |sp, k|
		var step, toneIdx, t, midi, amp, pan, pd;
		step = sp[0];
		toneIdx = sp[1];
		t = t0 + (step * 0.25 * b) + 0.005;
		midi = tones[toneIdx];
		amp = if ((step == 0) || (step == 8), { 0.19 }, { 0.145 });
		pan = 0.22 * (((k % 2) * 2) - 1);
		pd = if ((step % 4) == 0, { 1.0 }, { 0.75 });
		add.value(t, \shZheng, [\freq, midi.midicps, \amp, amp, \pan, pan, \dur, pd, \bright, 1.0]);
		// 附点八分回声（仅正拍），增加空间感
		if (((step % 4) == 0) && ((t + 0.4286 + 0.4) < loopDur)) {
			add.value(t + 0.4286, \shZheng, [\freq, midi.midicps, \amp, amp * 0.24, \pan, 0 - pan, \dur, pd * 0.8, \bright, 0.7]);
		};
	};
};

// ---------- 3) 笛子旋律：第 2、6、10 小节起各一句，末句为 2 小节收束 ----------
playMel = { |startBeat, phrase|
	phrase.do { |n|
		var bt, durSec;
		bt = startBeat + n[0];
		durSec = n[2] * b * 0.96;
		add.value((bt * b) + 0.005, \shDizi, [
			\freq, n[1].midicps, \dur, durSec, \amp, 0.15, \pan, 0.12, \vib, 5.2
		]);
	};
};
playMel.value(8.0, m1);
playMel.value(24.0, m2);
playMel.value(40.0, m1);
playMel.value(56.0, m3);

// ---------- 4) 灵幻电子钟磬分解：第 5 小节起，八分音符 + 两次回声 ----------
12.do { |bi|
	var barIdx, t0, high, seq, shift;
	barIdx = bi + 4;
	t0 = barIdx * 4.0 * b;
	high = [86, 89, 91, 93, 96, 98, 101, 103];
	seq = [0, 2, 1, 4, 2, 5, 3, 6];
	shift = barIdx % 3;
	8.do { |j|
		var t, idx, midi, pan, a;
		t = t0 + (j * 0.5 * b) + 0.005;
		idx = (seq[(j + shift) % 8] + (barIdx % 2)) % 8;
		midi = high[idx];
		pan = if (j.even, { -0.45 }, { 0.45 });
		a = if ((j % 4) == 0, { 0.05 }, { 0.036 });
		add.value(t, \shBell, [\freq, midi.midicps, \amp, a, \pan, pan, \decay, 0.38]);
		if ((t + 0.4286 + 0.15) < loopDur) {
			add.value(t + 0.4286, \shBell, [\freq, midi.midicps, \amp, a * 0.38, \pan, 0 - pan, \decay, 0.34]);
		};
		if ((t + 0.8571 + 0.15) < loopDur) {
			add.value(t + 0.8571, \shBell, [\freq, midi.midicps, \amp, a * 0.16, \pan, pan, \decay, 0.32]);
		};
	};
};

// ---------- 5) 打击乐：稳定 105 BPM 律动 + 第 8/16 小节过门 ----------
16.do { |bi|
	var t0;
	t0 = bi * 4.0 * b;
	// 大鼓：每小节 1、3 拍为主，3 拍后半拍补点；奇数小节 2 拍后半拍加弱击
	add.value(t0 + 0.005, \shDagu, [\amp, 0.42, \freq, 94]);
	add.value(t0 + (2.0 * b) + 0.005, \shDagu, [\amp, 0.36, \freq, 90]);
	add.value(t0 + (3.5 * b) + 0.005, \shDagu, [\amp, 0.22, \freq, 100]);
	if (bi.odd) {
		add.value(t0 + (1.5 * b) + 0.005, \shDagu, [\amp, 0.2, \freq, 98]);
	};
	// 小鼓：2、4 拍
	add.value(t0 + (1.0 * b) + 0.005, \shXiaogu, [\amp, 0.24, \pan, -0.15, \tone, 1.0]);
	add.value(t0 + (3.0 * b) + 0.005, \shXiaogu, [\amp, 0.26, \pan, -0.12, \tone, 1.02]);
	// 幽灵音（后半拍弱击，偶数小节）
	if (bi.even) {
		add.value(t0 + (2.75 * b) + 0.005, \shXiaogu, [\amp, 0.09, \pan, 0.2, \tone, 1.25]);
	};
	// 沙锤：每小节八个八分音符，强弱交替、左右摆动
	8.do { |j|
		var off, a, pan;
		off = j % 2;
		a = if (off == 1, { 0.08 }, { 0.052 });
		pan = if (off == 1, { 0.3 }, { -0.3 });
		add.value(t0 + (j * 0.5 * b) + 0.005, \shShaker, [\amp, a, \pan, pan, \decay, 0.045]);
	};
	// 第 8、16 小节末拍过门
	if ((bi == 7) || (bi == 15)) {
		add.value(t0 + (3.25 * b) + 0.005, \shXiaogu, [\amp, 0.14, \pan, 0.1, \tone, 1.1]);
		add.value(t0 + (3.5 * b) + 0.005, \shXiaogu, [\amp, 0.18, \pan, 0.1, \tone, 1.05]);
		add.value(t0 + (3.75 * b) + 0.005, \shXiaogu, [\amp, 0.22, \pan, 0.1, \tone, 1.0]);
	};
};

// ---------- 6) 铜锣重音与过渡扫频 ----------
[0.0, 32.0, 56.0].do { |bt, i|
	var a = if (i == 1, { 0.18 }, { 0.21 });
	add.value((bt * b) + 0.005, \shGong, [\amp, a, \freq, 92, \dur, 2.1, \pan, 0.0]);
};
// 第 8 小节前与循环末尾的升腾噪声（末尾段在边界前自然归零）
add.value((30.0 * b) + 0.005, \shRiser, [\amp, 0.13, \dur, 1.13, \pan, 0.0]);
add.value((62.0 * b) + 0.005, \shRiser, [\amp, 0.13, \dur, 1.13, \pan, 0.0]);

Score(events)
)
