(
// 山海灵阵 — bgm_boss：首领波变体（更紧张、带重鼓点，可循环）
// 120 BPM，16 小节（64 拍）= 32.000s，D 小调加入降五度（Ab）紧张色彩
// 编制：战鼓/边鼓/十六分沙锤 + 电子脉冲低音 + 十六分古筝轮指 + 铜管式和声 +
//       高音笛子紧急动机 + 震音三全音簇 + 铜锣/升腾噪声
var events, add, nid, b, loopDur, chords, roots, toneSets, patA, patB, motif, playMel, playGuzheng;
var master, dagu, xiaogu, shaker, zheng, dizi, pad, bell, gong, riser, bass, horn, trem;

events = [];
nid = 1000;
b = 60.0 / 120.0;
loopDur = 64.0 * b;

// ---------- 总线主控 ----------
master = SynthDef(\shBgmBossMaster, { |bus=16, gain=1.22|
	var sig = In.ar(bus, 2);
	sig = (sig * gain).tanh;
	Out.ar(0, sig * 0.94);
});

// 战鼓（更深、更长）
dagu = SynthDef(\shBossDagu, { |out=16, amp=0.46, freq=82|
	var env, body, skin, noise, sig;
	env = EnvGen.kr(Env.perc(0.004, 0.42, 1, -4), doneAction: 2);
	body = SinOsc.ar(freq * (1 + (1.2 * EnvGen.kr(Env([0, 1, 0], [0.006, 0.13], [-8, -5])))), 0, 1);
	skin = SinOsc.ar(freq * 1.5 * (1 + (0.45 * EnvGen.kr(Env([0, 1, 0], [0.004, 0.055])))), 0, 0.38);
	noise = BPF.ar(WhiteNoise.ar(0.85), 1100, 1.0) * EnvGen.kr(Env.perc(0.001, 0.032));
	sig = ((body + skin) * env) + (noise * 0.6);
	Out.ar(out, sig * amp);
});

// 边鼓（金属感鼓边）
xiaogu = SynthDef(\shBossXiaogu, { |out=16, amp=0.25, pan= -0.12, tone=1.0|
	var env, noise, body, sig;
	env = EnvGen.kr(Env.perc(0.001, 0.115, 1, -5), doneAction: 2);
	noise = BPF.ar(WhiteNoise.ar(1), 2400 * tone, 1.2) * 1.7;
	body = SinOsc.ar(205 * tone * (1 + (0.55 * EnvGen.kr(Env.perc(0.002, 0.028)))), 0, 0.6);
	sig = (noise + body) * env;
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 十六分沙锤（高频金属沙响）
shaker = SynthDef(\shBossShaker, { |out=16, amp=0.05, pan=0.0, decay=0.028|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.0015, decay, 1, -3), doneAction: 2);
	sig = HPF.ar(WhiteNoise.ar(1), 7500) * 0.7;
	Out.ar(out, Pan2.ar(sig * env * amp, pan));
});

// 古筝（更短促、更硬朗的轮指拨弦）
zheng = SynthDef(\shBossZheng, { |out=16, freq=293.66, amp=0.13, pan=0.0, dur=0.5, bright=1.25|
	var bend, pluck, tone, sig;
	bend = 1 + (0.016 * EnvGen.kr(Env([0, 1, 0], [0.02, 0.16], [3, -3])));
	tone = Mix.new(Array.fill(6, { |k|
		var kk, f, a, d;
		kk = k + 1;
		f = freq * kk * (1 + (0.0006 * kk * kk)) * bend;
		a = 1 / (1 + (kk * 0.78));
		a = a * (1 + (0.2 * bright * (k % 2)));
		d = dur / (1 + (k * 0.36));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.0012, d, 1, -5))
	}));
	pluck = BPF.ar(WhiteNoise.ar(1), freq * 3.6, 0.8) * EnvGen.kr(Env.perc(0.0008, 0.016));
	sig = (tone * 0.52) + (pluck * 0.4 * bright);
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 笛子（高音紧急动机）
dizi = SynthDef(\shBossDizi, { |out=16, freq=587.33, amp=0.15, pan=0.1, dur=0.4, vib=6.0|
	var env, scoop, vibrato, f, tone, breath, sig;
	env = EnvGen.kr(Env.linen(0.03, dur * 0.6, dur * 0.36, 1, -3), doneAction: 2);
	scoop = 1 + (0.02 * EnvGen.kr(Env([0, 1, 0], [0.025, 0.055], [2, -2])));
	vibrato = 1 + (0.006 * EnvGen.kr(Env.linen(dur * 0.35, dur * 0.4, dur * 0.25)) * SinOsc.kr(vib, 0));
	f = freq * scoop * vibrato;
	tone = SinOsc.ar(f, 0, 0.58)
		+ (SinOsc.ar(f * 2, 0, 0.2) * (0.7 + (0.3 * SinOsc.kr(vib * 0.5, 0))))
		+ SinOsc.ar(f * 3, 0, 0.07);
	breath = (BPF.ar(WhiteNoise.ar(1), freq * 2.1, 1.6) * 0.35) + (HPF.ar(WhiteNoise.ar(0.3), 5000) * 0.6);
	sig = (tone + (breath * 0.4)) * env;
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 暗色铺底
pad = SynthDef(\shBossPad, { |out=16, freq=73.42, amp=0.42, dur=3.7, cutoff=750|
	var env, l, r, sigl, sigr;
	env = EnvGen.kr(Env.linen(dur * 0.2, dur * 0.5, dur * 0.3, 1, -3), doneAction: 2);
	l = Saw.ar(freq * 0.995, 0.36) + Saw.ar(freq * 1.006, 0.26) + Saw.ar(freq * 2.004, 0.14) + SinOsc.ar(freq * 0.5, 0, 0.34);
	r = Saw.ar(freq * 0.996, 0.36) + Saw.ar(freq * 1.007, 0.26) + Saw.ar(freq * 1.996, 0.14) + SinOsc.ar(freq * 0.5, 0, 0.34);
	sigl = LPF.ar(l, cutoff) * env * amp * 0.22;
	sigr = LPF.ar(r, cutoff) * env * amp * 0.22;
	Out.ar(out, [sigl, sigr]);
});

// 灵幻钟磬
bell = SynthDef(\shBossBell, { |out=16, freq=1174.66, amp=0.04, pan=0.0, decay=0.3, ratio=2.41, index=1.7|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.001, decay * 0.35, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 1) * env;
	sig = sig + (SinOsc.ar(freq * 2.0, 0, 0.25) * EnvGen.kr(Env.perc(0.002, decay * 0.5, 1, -5)));
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 铜锣
gong = SynthDef(\shBossGong, { |out=16, freq=86, amp=0.22, dur=1.9, pan=0.0|
	var ratios, sig, air;
	ratios = [1, 1.48, 2.02, 2.74, 3.36, 4.18, 5.43, 6.71];
	sig = Mix.new(Array.fill(8, { |k|
		var f, a, d;
		f = freq * ratios[k];
		a = 1 / (1 + (k * 0.75));
		d = dur * (1 - (k * 0.085));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.005 + (k * 0.003), d, 1, -4))
	}));
	air = BPF.ar(WhiteNoise.ar(1), freq * 11, 1.1) * EnvGen.kr(Env.perc(0.003, 0.24, 1, -5));
	sig = (sig * 0.36) + (air * 0.55);
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 升腾噪声扫频
riser = SynthDef(\shBossRiser, { |out=16, amp=0.14, dur=0.99, pan=0.0|
	var env, sweep, noise, tone, sig;
	env = EnvGen.kr(Env.linen(dur * 0.6, dur * 0.08, dur * 0.32, 1, 3), doneAction: 2);
	sweep = EnvGen.kr(Env([400, 6000], [dur * 0.95], [4]));
	noise = BPF.ar(WhiteNoise.ar(1), sweep, 2.2) * 2.0;
	tone = SinOsc.ar(EnvGen.kr(Env([160, 760], [dur * 0.9], [4])), 0, 0.32);
	sig = ((noise * 0.6) + tone) * env;
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 电子脉冲低音
bass = SynthDef(\shBossBass, { |out=16, freq=73.42, amp=0.3, dur=0.22, accent=0.0|
	var env, cut, osc, sig;
	env = EnvGen.kr(Env.perc(0.004, dur, 1, -4), doneAction: 2);
	cut = EnvGen.kr(Env([240 + (accent * 520), 120], [0.085], [-3]));
	osc = Saw.ar(freq, 0.6) + Saw.ar(freq * 1.007, 0.3) + Pulse.ar(freq * 0.5, 0.5, 0.35);
	sig = LPF.ar(osc, cut) * env;
	Out.ar(out, sig * amp);
});

// 铜管式和声重音（锯齿 + 低通包络 + 五度/八度）
horn = SynthDef(\shBossHorn, { |out=16, freq=110, amp=0.18, dur=0.55, pan=0.0|
	var env, cut, sigl, sigr;
	env = EnvGen.kr(Env([0, 1, 0.72, 0], [0.035, dur * 0.45, dur * 0.5], [2, 0, -3]), doneAction: 2);
	cut = 420 + (EnvGen.kr(Env([0, 1, 0.3], [0.08, dur * 0.6], [3, -2])) * 1500);
	sigl = (Saw.ar(freq * 0.997, 0.4) + Saw.ar(freq * 1.5, 0.26) + Saw.ar(freq * 2.0, 0.16));
	sigr = (Saw.ar(freq * 1.003, 0.4) + Saw.ar(freq * 1.498, 0.26) + Saw.ar(freq * 2.004, 0.16));
	sigl = LPF.ar(sigl, cut) * env * amp * 0.45;
	sigr = LPF.ar(sigr, cut) * env * amp * 0.45;
	Out.ar(out, [sigl, sigr]);
});

// 震音三全音簇（弦乐式紧张感）
trem = SynthDef(\shBossTrem, { |out=16, freq=293.66, amp=0.075, dur=2.0, pan= -0.25|
	var env, lfo, l, r, sigl, sigr;
	env = EnvGen.kr(Env.linen(dur * 0.15, dur * 0.6, dur * 0.25, 1, -2), doneAction: 2);
	lfo = 0.62 + (0.38 * SinOsc.kr(9.5, 0, 1));
	l = Saw.ar(freq * 0.997, 0.4) + Saw.ar(freq * 1.005, 0.3);
	r = Saw.ar(freq * 0.996, 0.4) + Saw.ar(freq * 1.002, 0.3);
	sigl = BPF.ar(l, freq * 2.2, 0.9) * lfo * env * amp;
	sigr = BPF.ar(r, freq * 2.4, 0.9) * lfo * env * amp;
	Out.ar(out, [sigl, sigr]);
});

[master, dagu, xiaogu, shaker, zheng, dizi, pad, bell, gong, riser, bass, horn, trem].do { |d|
	events = events.add([0, [\d_recv, d.asBytes]]);
};
events = events.add([0.001, [\s_new, \shBgmBossMaster, 9999, 0, 0, \bus, 16, \gain, 1.22]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// ---------- 和声材料：每两小节一换 D → Bb → G → A（循环两遍） ----------
chords = [
	[73.42, 110.0, 146.83, 174.61, 207.65],   // Dm(+b5): D2 A2 D3 F3 Ab3
	[58.27, 87.31, 116.54, 146.83, 174.61],   // Bb: Bb1 F2 Bb2 D3 F3
	[98.0, 146.83, 196.0, 233.08, 293.66],    // Gm: G2 D3 G3 Bb3 D4
	[110.0, 164.81, 220.0, 233.08, 277.18]    // A7(b9): A2 E3 A3 Bb3 C#4
];
roots = [73.42, 58.27, 98.0, 110.0];          // 低音根音（与和弦对应）
toneSets = [
	[62, 65, 69, 72, 74, 77, 81, 84],  // D F A C D F A C
	[58, 62, 65, 70, 74, 77, 82, 86],  // Bb D F Bb D F Bb D
	[55, 58, 62, 67, 70, 74, 79, 82],  // G Bb D G Bb D G Bb
	[57, 62, 64, 69, 72, 76, 81, 84]   // A D E A C E A C
];
// 十六分古筝音型（每小节 16 个音，循环两小节交替）
patA = [[0, 0], [1, 2], [2, 1], [3, 3], [4, 2], [5, 4], [6, 3], [7, 2], [8, 0], [9, 2], [10, 1], [11, 3], [12, 4], [13, 5], [14, 4], [15, 3]];
patB = [[0, 4], [1, 3], [2, 4], [3, 2], [4, 3], [5, 1], [6, 2], [7, 3], [8, 4], [9, 3], [10, 2], [11, 4], [12, 5], [13, 4], [14, 3], [15, 2]];

// 笛子紧急动机（4 小节，16 拍）
motif = [
	[0.0, 74, 0.45], [0.5, 77, 0.45], [1.0, 81, 0.9], [2.0, 80, 0.45], [2.5, 81, 0.45], [3.0, 77, 0.8],
	[4.0, 74, 0.45], [4.5, 77, 0.45], [5.0, 79, 0.45], [5.5, 81, 0.45], [6.0, 84, 0.9], [7.0, 81, 0.8],
	[8.0, 86, 0.9], [9.0, 84, 0.45], [9.5, 81, 0.45], [10.0, 80, 0.45], [10.5, 81, 0.45], [11.0, 77, 0.8],
	[12.0, 74, 0.45], [12.5, 77, 0.45], [13.0, 80, 0.45], [13.5, 79, 0.45], [14.0, 77, 0.45], [14.5, 74, 1.2]
];

// ---------- 1) 暗色铺底（每两小节一次；末段 3.6s 内收束） ----------
8.do { |i|
	var ci, t, ch, cut, sel;
	ci = i % 4;
	t = (i * 8 * b) + 0.005;
	ch = chords[ci];
	cut = [760, 660, 720, 820][ci];
	sel = [0, 1, 2, 3, 4];
	sel.do { |si|
		var pd = if (i == 7, { 3.55 }, { 3.75 });
		add.value(t, \shBossPad, [\freq, ch[si], \amp, 0.42, \dur, pd, \cutoff, cut]);
	};
};

// ---------- 2) 电子脉冲低音：每小节八个八分音符，正拍重音 ----------
16.do { |bi|
	var ci, t0, rf;
	ci = (bi / 2).floor.asInteger % 4;
	rf = roots[ci];
	t0 = bi * 4.0 * b;
	8.do { |j|
		var t, acc, a;
		t = t0 + (j * 0.5 * b) + 0.005;
		acc = if ((j == 0) || (j == 4), { 1.0 }, { 0.25 });
		a = if ((j == 0) || (j == 4), { 0.32 }, { 0.24 });
		add.value(t, \shBossBass, [\freq, rf, \amp, a, \dur, 0.21, \accent, acc]);
	};
};

// ---------- 3) 古筝十六分轮指：第 3 小节起进入，前两小节留白 ----------
playGuzheng = { |startBar, endBar, ampBase, durBase|
	(startBar..(endBar - 1)).do { |bi|
		var ci, pat, tones, t0;
		ci = (bi / 2).floor.asInteger % 4;
		pat = if (bi.even, { patA }, { patB });
		tones = toneSets[ci];
		t0 = bi * 4.0 * b;
		pat.do { |sp, k|
			var step, idx, t, midi, amp, pan;
			step = sp[0];
			idx = sp[1];
			t = t0 + (step * 0.25 * b) + 0.005;
			midi = tones[idx];
			amp = if ((step % 4) == 0, { ampBase * 1.22 }, { ampBase });
			pan = 0.28 * (((k % 2) * 2) - 1);
			add.value(t, \shBossZheng, [\freq, midi.midicps, \amp, amp, \pan, pan, \dur, durBase, \bright, 1.25]);
		};
	};
};
playGuzheng.value(2, 16, 0.12, 0.48);

// ---------- 4) 笛子紧急动机：第 5 小节与第 13 小节各一次 ----------
playMel = { |startBeat, phrase, ampBase|
	phrase.do { |n|
		var bt, durSec;
		bt = startBeat + n[0];
		durSec = n[2] * b * 0.95;
		add.value((bt * b) + 0.005, \shBossDizi, [\freq, n[1].midicps, \dur, durSec, \amp, ampBase, \pan, 0.1, \vib, 6.0]);
	};
};
playMel.value(16.0, motif, 0.155);
playMel.value(48.0, motif, 0.165);

// ---------- 5) 铜管式和声重音：每小节 1、3 拍后半拍 ----------
16.do { |bi|
	var ci, rf, t0;
	ci = (bi / 2).floor.asInteger % 4;
	// 以和弦音构成强力和声（根音 / 五度 / 八度）
	rf = [146.83, 116.54, 196.0, 220.0][ci];
	t0 = bi * 4.0 * b;
	// 每小节第 1 拍重音
	add.value(t0 + 0.005, \shBossHorn, [\freq, rf, \amp, 0.2, \dur, 0.52, \pan, 0.0]);
	add.value(t0 + 0.005, \shBossHorn, [\freq, rf * 1.5, \amp, 0.13, \dur, 0.5, \pan, -0.15]);
	// 每小节第 3 拍后半拍短促回应
	add.value(t0 + (2.5 * b) + 0.005, \shBossHorn, [\freq, rf, \amp, 0.16, \dur, 0.36, \pan, 0.12]);
	add.value(t0 + (3.5 * b) + 0.005, \shBossHorn, [\freq, rf * 1.5, \amp, 0.12, \dur, 0.3, \pan, -0.1]);
};

// ---------- 6) 震音三全音簇：第 5～16 小节，每 4 拍一次 ----------
[16.0, 24.0, 32.0, 40.0, 48.0, 56.0].do { |bt, i|
	var root, t;
	t = (bt * b) + 0.005;
	if (i < 5) {
		root = [293.66, 207.65][i % 2];   // D4 / Ab4 交替
	} {
		root = 293.66;
	};
	add.value(t, \shBossTrem, [\freq, root, \amp, 0.075, \dur, 1.95, \pan, -0.25]);
	add.value(t, \shBossTrem, [\freq, root * 1.4142, \amp, 0.06, \dur, 1.95, \pan, 0.25]);
};

// ---------- 7) 灵幻钟磬：后半段八分音符紧张点缀 ----------
8.do { |bi|
	var barIdx, t0, high, seq, shift;
	barIdx = bi + 8;
	t0 = barIdx * 4.0 * b;
	high = [86, 91, 93, 96, 98, 101, 103, 104];
	seq = [0, 3, 1, 4, 2, 5, 3, 6];
	shift = barIdx % 2;
	8.do { |j|
		var t, idx, midi, pan, a;
		t = t0 + (j * 0.5 * b) + 0.005;
		idx = (seq[(j + shift) % 8] + (barIdx % 2)) % 8;
		midi = high[idx];
		pan = if (j.even, { -0.5 }, { 0.5 });
		a = if ((j % 4) == 2, { 0.042 }, { 0.03 });
		add.value(t, \shBossBell, [\freq, midi.midicps, \amp, a, \pan, pan, \decay, 0.26]);
		if ((t + 0.375 + 0.12) < loopDur) {
			add.value(t + 0.375, \shBossBell, [\freq, midi.midicps, \amp, a * 0.4, \pan, 0 - pan, \decay, 0.24]);
		};
	};
};

// ---------- 8) 战鼓与边鼓：120 BPM 推进律动 ----------
16.do { |bi|
	var t0;
	t0 = bi * 4.0 * b;
	// 战鼓切分重音
	add.value(t0 + 0.005, \shBossDagu, [\amp, 0.46, \freq, 82]);
	add.value(t0 + (0.75 * b) + 0.005, \shBossDagu, [\amp, 0.22, \freq, 92]);
	add.value(t0 + (1.5 * b) + 0.005, \shBossDagu, [\amp, 0.36, \freq, 86]);
	add.value(t0 + (2.0 * b) + 0.005, \shBossDagu, [\amp, 0.44, \freq, 80]);
	add.value(t0 + (3.0 * b) + 0.005, \shBossDagu, [\amp, 0.3, \freq, 88]);
	add.value(t0 + (3.5 * b) + 0.005, \shBossDagu, [\amp, 0.26, \freq, 94]);
	// 边鼓：2、4 拍主击 + 十六分弱击
	add.value(t0 + (1.0 * b) + 0.005, \shBossXiaogu, [\amp, 0.24, \pan, -0.12, \tone, 1.0]);
	add.value(t0 + (3.0 * b) + 0.005, \shBossXiaogu, [\amp, 0.27, \pan, 0.15, \tone, 1.06]);
	add.value(t0 + (1.75 * b) + 0.005, \shBossXiaogu, [\amp, 0.1, \pan, 0.25, \tone, 1.22]);
	add.value(t0 + (2.75 * b) + 0.005, \shBossXiaogu, [\amp, 0.11, \pan, -0.25, \tone, 1.18]);
	// 十六分沙锤：强弱交替、左右摆动
	16.do { |j|
		var a, pan, decay;
		a = if ((j % 4) == 0, { 0.07 }, { if ((j % 2) == 0, { 0.05 }, { 0.036 }) });
		pan = if ((j % 2) == 0, { -0.32 }, { 0.32 });
		decay = if ((j % 4) == 0, { 0.032 }, { 0.024 });
		add.value(t0 + (j * 0.25 * b) + 0.005, \shBossShaker, [\amp, a, \pan, pan, \decay, decay]);
	};
	// 过门：第 8、16 小节末拍十六分边鼓渐强
	if ((bi == 7) || (bi == 15)) {
		[0.25, 0.5, 0.75].do { |frac, k|
			add.value(t0 + ((3.0 + frac) * b) + 0.005, \shBossXiaogu, [\amp, 0.15 + (k * 0.05), \pan, 0.1, \tone, 1.0 + (k * 0.04)]);
		};
		add.value(t0 + (3.5 * b) + 0.005, \shBossDagu, [\amp, 0.24, \freq, 96]);
		add.value(t0 + (3.75 * b) + 0.005, \shBossDagu, [\amp, 0.3, \freq, 100]);
	};
};

// ---------- 9) 铜锣重音与升腾噪声 ----------
[0.0, 32.0, 60.0].do { |bt, i|
	var a = if (i == 1, { 0.19 }, { 0.22 });
	add.value((bt * b) + 0.005, \shBossGong, [\amp, a, \freq, 86, \dur, 1.85, \pan, 0.0]);
};
add.value((30.0 * b) + 0.005, \shBossRiser, [\amp, 0.14, \dur, 0.99, \pan, 0.0]);
add.value((62.0 * b) + 0.005, \shBossRiser, [\amp, 0.14, \dur, 0.99, \pan, 0.0]);

Score(events)
)
