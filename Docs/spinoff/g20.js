// 3장 오사카 G20 악수 (type: handshake). 테스트본(Docs/prototypes/g20-handshake.html)을 본게임으로 옮긴 것.
// 앞 정상들이 빠르게 스치고 → 여섯 번째 한국 대통령 → 누르고 있는 동안 악수(숫자 없음, 셔터·심장 소리·고리 색으로 감을 잡는다) → 비서관 반응.
// 결산 화면은 없다(팀원 피드백). 끝나면 { d: 의심 증가, news: 외신 제목, flags } 를 app.js 에 돌려주고, app.js 가 의심·속보·다음 장면을 처리한다.
window.G20 = (() => {
  const css = `
#g20{position:absolute;inset:0;z-index:1;overflow:hidden;background:#000;user-select:none;-webkit-user-select:none;-webkit-touch-callout:none}
#g20 .photo{position:absolute;inset:0;opacity:0;transition:opacity 1.2s;overflow:hidden}
#g20 .photo.on{opacity:1}#g20 .photo img{width:100%;height:100%;object-fit:cover;display:block;animation:push 14s ease-out both;transition:filter 2.5s}
#g20 .photo.far img{filter:blur(7px) brightness(.55)}#g20 .photo.hold img{animation:push 14s ease-out both,g20beat 1s ease-in-out infinite}
@keyframes g20beat{0%,100%{translate:0 0}12%{translate:0 .35%}}
#g20 .photo.rush img{filter:saturate(.85) contrast(1.05)}#g20 .photo.punch img{animation:g20punch .35s ease-out !important}
@keyframes g20punch{0%{transform:scale(1.12)}100%{transform:scale(1.03)}}#g20 .photo.flip img{scale:-1 1}
#g20 .photo.hug img{animation:g20hug 1.6s ease-in forwards !important}@keyframes g20hug{to{transform:scale(1.6) translateY(-4%);filter:blur(10px) brightness(.6)}}
#g20.slow .photo img{filter:saturate(.35) brightness(.8);transition:filter 2.5s}
#g20 .bursts{position:absolute;inset:0;pointer-events:none;overflow:hidden}
#g20 .bursts i{position:absolute;width:14cqw;height:14cqw;margin:-7cqw;border-radius:50%;background:radial-gradient(circle,#fff 0,#fffd 12%,#fff4 35%,#fff0 70%);mix-blend-mode:screen;animation:g20burst .35s ease-out forwards}
@keyframes g20burst{0%{opacity:1;transform:scale(.6)}100%{opacity:0;transform:scale(1.3)}}
#g20 .tint{position:absolute;inset:0;pointer-events:none;background:radial-gradient(ellipse at center,transparent 35%,#6a0000);opacity:0;transition:opacity 1.5s}
#g20 .white{position:absolute;inset:0;background:#fff;opacity:0;pointer-events:none;transition:opacity .35s}#g20 .white.on{opacity:.6;transition:none}
#g20 .vig{position:absolute;inset:0;pointer-events:none;opacity:0;transition:opacity 2s;box-shadow:inset 0 0 18cqw 8cqw #000}
#g20 .vig.on,#g20.slow .vig{opacity:1}#g20 .vig.on{animation:g20heart 1s ease-in-out infinite}
@keyframes g20heart{0%,100%{box-shadow:inset 0 0 18cqw 8cqw #000}12%{box-shadow:inset 0 0 23cqw 12cqw #000}}
#g20 .who{position:absolute;left:0;right:0;top:40%;text-align:center;font-size:3.6cqw;font-weight:700;letter-spacing:.04em;text-shadow:0 0 .4em #000,0 0 1em #000;opacity:0;pointer-events:none}
#g20 .who.on{animation:g20who .9s ease-out forwards}@keyframes g20who{0%{opacity:0;transform:translateX(3cqw)}20%{opacity:1;transform:none}80%{opacity:1}100%{opacity:0;transform:translateX(-3cqw)}}
#g20 .who small{display:block;font-size:.38em;font-weight:400;color:#ccc;margin-top:.3em}
#g20 .cue{position:absolute;left:0;right:0;top:20%;text-align:center;font-family:Gulim,"굴림","Gowun Dodum",sans-serif;font-size:2.1cqw;text-shadow:0 0 .4em #000,0 0 .9em #000;opacity:0;transition:opacity .4s;white-space:pre-line;pointer-events:none}
#g20 .cue.on{opacity:1}#g20 .cue.hint{color:#ffd080}#g20 .cue.warn{color:#ffb0b0}
#g20 .q{position:absolute;left:0;right:0;bottom:22%;text-align:center;font-size:1.6cqw;color:#ffd080;text-shadow:0 0 .4em #000,0 0 .8em #000;opacity:0;transition:opacity .6s;pointer-events:none}
#g20 .q.on{opacity:1}#g20 .q small{display:block;font-size:.72em;color:#ccc;margin-top:.4em}
#g20 .pump{position:absolute;left:0;right:0;bottom:12%;text-align:center;font-size:1.25cqw;color:#ccc;text-shadow:0 0 .4em #000;opacity:0;transition:opacity .6s;pointer-events:none}#g20 .pump.on{opacity:1}
#g20 .hit{position:absolute;left:30%;right:30%;top:35%;bottom:20%;z-index:2;cursor:pointer;touch-action:none;display:none}
#g20 .grip{position:absolute;width:6cqw;height:6cqw;margin:-3cqw;border:2px solid #ffd080;border-radius:50%;pointer-events:none;animation:g20grip .5s ease-out forwards}
@keyframes g20grip{from{opacity:1;transform:scale(.4)}to{opacity:0;transform:scale(1.8)}}
#g20 .gripUI{position:absolute;z-index:3;width:9cqw;height:9cqw;margin:-4.5cqw;pointer-events:none;display:none;--c:#fff}#g20 .gripUI.on{display:block}
#g20 .gripUI svg{width:100%;height:100%;overflow:visible;transition:transform .12s}
#g20 .gripUI .rim{fill:none;stroke:var(--c);stroke-width:5;opacity:.9;filter:drop-shadow(0 0 .5cqw var(--c))}
#g20 .gripUI .spin{fill:none;stroke:var(--c);stroke-width:2.5;stroke-dasharray:6 10;opacity:.7;transform-origin:50px 50px;animation:g20spin 3s linear infinite}@keyframes g20spin{to{transform:rotate(360deg)}}
#g20 .gripUI .core{fill:var(--c);opacity:.18}
#g20 .gripUI b{position:absolute;left:50%;top:50%;transform:translate(-50%,-50%);font-size:1.5cqw;font-weight:700;color:var(--c);text-shadow:0 0 .4em #000;white-space:nowrap}
#g20 .gripUI.beat svg{animation:g20gbeat .35s ease-out}@keyframes g20gbeat{0%{transform:scale(1.28)}100%{transform:scale(1)}}
#g20 .gripUI.squash svg{transform:scale(1.15,.82)}#g20 .gripUI.danger svg{animation:g20shake .18s linear infinite}@keyframes g20shake{25%{translate:-.25cqw 0}75%{translate:.25cqw 0}}
#g20 .letgo{position:absolute;pointer-events:none;width:9cqw;height:9cqw;margin:-4.5cqw;border:3px solid #fff;border-radius:50%;animation:g20letgo .5s ease-out forwards}@keyframes g20letgo{to{transform:scale(2.2);opacity:0}}
#g20 .ready{position:absolute;z-index:3;left:44%;top:53%;width:9cqw;height:9cqw;margin:-4.5cqw;pointer-events:none;display:none}#g20 .ready.on{display:block}
#g20 .ready i{position:absolute;inset:0;border-radius:50%;box-sizing:border-box}
#g20 .ready .target{border:.3cqw solid #fff9;box-shadow:0 0 .8cqw #0008}
#g20 .ready .approach{border:.25cqw solid #fff;opacity:0}#g20 .ready.on .approach{animation:g20appr 1.4s cubic-bezier(.4,0,.9,.6) forwards}
@keyframes g20appr{0%{transform:scale(3.2);opacity:0}25%{opacity:.9}100%{transform:scale(1);opacity:1}}
#g20 .ready.go .approach{display:none}#g20 .ready.go .target{border-color:#fff;background:#ffffff22;animation:g20rgo .9s ease-out infinite}
@keyframes g20rgo{0%{box-shadow:0 0 0 0 #fffa,0 0 1.2cqw #fff8}100%{box-shadow:0 0 0 2.4cqw #fff0,0 0 1.2cqw #fff8}}
#g20 .ready b{position:absolute;left:50%;top:50%;transform:translate(-50%,-50%);font-size:1.5cqw;font-weight:700;color:#fff;text-shadow:0 0 .4em #000;opacity:0;transition:opacity .2s;white-space:nowrap}
#g20 .ready em{position:absolute;left:50%;top:calc(100% + 1.2cqw);transform:translateX(-50%);font-style:normal;font-size:1.25cqw;color:#fff;white-space:nowrap;text-shadow:0 0 .4em #000,0 0 .8em #000;opacity:0;transition:opacity .3s}
#g20 .ready.go b,#g20 .ready.go em{opacity:1}
#g20.out{opacity:0;transition:opacity 1s}
#sub.whisper{font-size:2.1cqw;font-style:italic;color:#d8d8d8;letter-spacing:.06em}`;

  const BEFORE = [['사우디 왕세자', '첫 번째'], ['메르켈', '두 번째'], ['모디', '세 번째'], ['시진핑', '네 번째'], ['……', '다섯 번째']];
  const CUES = [   // [초, 대사, 종류]  7.4초 무렵 그의 손에서 힘이 빠지는 것이 「놓을 때」의 단서
    [1.2, '(셔터가 한꺼번에 쏟아진다.)', ''], [3.2, '나: (웃어야 하나. 어느 정도로?)', ''], [5.4, '(그가 짧게 고개를 끄덕인다.)', ''],
    [7.4, '(그의 손에서 힘이 빠진다.)', 'hint'], [9.6, '(그가 손을 슬며시 빼려 한다.)', 'warn'], [11.4, '(기자단) ……왜 안 놓지?', 'warn'], [13.2, '비서관: (낮게) 총리님……', 'warn']];

  function run(o) {   // o: { ctx(): AudioContext, out(): 소리 나갈 곳, sound(): 켜짐 여부, media: 'media/', sub(text), done(result) }
    if (!document.getElementById('g20-css')) { const st = document.createElement('style'); st.id = 'g20-css'; st.textContent = css; document.head.appendChild(st); }
    const R = document.createElement('div'); R.id = 'g20';
    R.innerHTML = `<div class="photo" data-p="1"><img alt="" src="${o.media}g20-approach.jpg"></div><div class="photo" data-p="2"><img alt="" src="${o.media}g20-shake.jpg"></div>
      <div class="bursts"></div><div class="tint"></div><div class="white"></div><div class="vig"></div><div class="who"></div><div class="cue"></div>
      <div class="gripUI"><svg viewBox="0 0 100 100"><circle class="core" cx="50" cy="50" r="40"/><circle class="spin" cx="50" cy="50" r="46"/><circle class="rim" cx="50" cy="50" r="38"/></svg><b>꾹</b></div>
      <div class="pump">위아래로 움직이면 손을 흔든다 · 키보드는 ↑↓</div><div class="q"></div>
      <div class="ready"><i class="target"></i><i class="approach"></i><b>꾹</b><em>지금 · 누르고 있는 동안 악수가 이어진다</em></div><div class="hit" role="button" aria-label="손을 잡는다"></div>`;
    const stage = document.getElementById('stage'); stage.appendChild(R);
    const $ = s => R.querySelector(s), alive = () => R.isConnected;
    const P1 = $('[data-p="1"]'), P2 = $('[data-p="2"]'), H = $('.hit'), G = $('.gripUI'), RD = $('.ready');
    let T = []; const at = (s, f) => T.push(setTimeout(() => alive() && f(), s * 1000));
    const photo = n => { P1.classList.toggle('on', n === 1); P2.classList.toggle('on', n === 2); };
    const say = (t, cls = '') => { o.sub(t); const s = document.getElementById('sub'); if (s && cls) s.className = cls; };   // 자막 모양은 본게임 say()를 따르고, 속삭임만 따로

    // ── 소리: 본게임 오디오(AU)로 낸다. 파일이 없으면 합성음
    const A = () => o.ctx(), OUT = () => o.out() || A().destination, on = () => o.sound() && A();
    function tone(f, d, v, t0 = 0, type = 'sine') { if (!on()) return; const a = A(), t = a.currentTime + t0, os = a.createOscillator(), g = a.createGain();
      os.type = type; os.frequency.setValueAtTime(f, t); g.gain.setValueAtTime(.0001, t); g.gain.exponentialRampToValueAtTime(v, t + .015); g.gain.exponentialRampToValueAtTime(.0001, t + d);
      os.connect(g).connect(OUT()); os.start(t); os.stop(t + d + .05); }
    function noise(d, v, hp, t0 = 0) { if (!on()) return; const a = A(), n = Math.floor(a.sampleRate * d), b = a.createBuffer(1, n, a.sampleRate), x = b.getChannelData(0);
      for (let i = 0; i < n; i++) x[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / n, 2.5);
      const s = a.createBufferSource(), f = a.createBiquadFilter(), g = a.createGain(); s.buffer = b; f.type = 'highpass'; f.frequency.value = hp; g.gain.value = v;
      s.connect(f).connect(g).connect(OUT()); s.start(a.currentTime + t0); }
    const BUF = run.BUF || (run.BUF = {});
    if (A()) ['sfx-camera-burst', 'sfx-heartbeat', 'sfx-press'].forEach(n => { if (BUF[n]) return;
      fetch(o.media + n + '.mp3').then(r => r.ok ? r.arrayBuffer() : Promise.reject()).then(b => A().decodeAudioData(b)).then(d => BUF[n] = d).catch(() => {}); });
    function play(n, { off = 0, dur, vol = 1, loop = false } = {}) { if (!on() || !BUF[n]) return null; const a = A(), s = a.createBufferSource(), g = a.createGain();
      s.buffer = BUF[n]; s.loop = loop; g.gain.value = vol; s.connect(g).connect(OUT()); loop ? s.start() : s.start(a.currentTime, off, dur); s._g = g; return s; }
    const heartbeat = () => { if (!play('sfx-heartbeat', { dur: .95 })) { tone(60, .18, .9); tone(50, .2, .6, .2); } };
    const shutter = () => { if (!play('sfx-camera-burst', { off: Math.random() * 4.5, dur: .7, vol: .8 })) { noise(.035, .35, 3000); noise(.05, .25, 2000, .07); } };
    const shakeSnd = () => { tone(140, .09, .5, 0, 'triangle'); noise(.06, .22, 900, .01); noise(.12, .08, 2500, .05); shutter(); };
    const step = () => noise(.08, .18, 300);
    let amb = null; const crowd = v => { if (amb) { try { amb.stop(); } catch (_) {} amb = null; } if (v) amb = play('sfx-press', { loop: true, vol: .35 }); };
    const duck = (v, rate, k) => { try { amb._g.gain.setTargetAtTime(v, A().currentTime, k); amb.playbackRate.setTargetAtTime(rate, A().currentTime, k); } catch (_) {} };

    const white = $('.white');
    function camFlash(big) { if (big) { white.classList.add('on'); requestAnimationFrame(() => requestAnimationFrame(() => white.classList.remove('on'))); } }
    function burst(n) { for (let k = 0; k < n; k++) { const i = document.createElement('i'), left = Math.random() < .5;
      i.style.left = (left ? 2 + Math.random() * 24 : 74 + Math.random() * 24) + '%'; i.style.top = (18 + Math.random() * 40) + '%';
      i.style.animationDelay = (Math.random() * .25) + 's'; $('.bursts').appendChild(i); setTimeout(() => i.remove(), 700); } }
    function cue(text, cls) { const c = $('.cue'); c.className = 'cue'; void c.offsetWidth; c.textContent = text; c.className = 'cue on ' + (cls || ''); clearTimeout(cue.t); cue.t = setTimeout(() => c.classList.remove('on'), 1900); }

    // ── 자막: 본게임 자막 자리(#sub)에, 누르면(또는 스페이스) 다음
    let nextLine = null, phase = '';
    function lines(list, done) { let i = 0;
      const go = () => { clearTimeout(go.t); if (!alive()) return; if (i >= list.length) { nextLine = null; return done && done(); }
        const [txt, f, sec, cls] = list[i++]; say(txt, cls); f && f(); nextLine = go; go.t = setTimeout(go, (sec || 3) * 1000); T.push(go.t); };
      go(); }
    R.addEventListener('click', e => { if (e.target !== H) nextLine && nextLine(); });
    const subClick = () => alive() && nextLine && nextLine(); document.getElementById('sub')?.addEventListener('click', subClick);

    // ── 1. 입장
    crowd(true); photo(1); P1.classList.add('far');
    at(.3, () => { shutter(); camFlash(); }); at(1.1, shutter);
    lines([['2019년 6월 28일, 인텍스 오사카.\n의장국 총리로서 정상들을 한 명씩 맞이한다.', null, 4]], rush);

    // ── 2. 앞 정상들: 1.3초마다(누르면 바로) 다음 악수
    function rush() { phase = 'rush'; say(''); photo(2); P2.classList.add('rush');
      let i = 0; const go = () => { clearTimeout(go.t); if (!alive()) return; if (i >= BEFORE.length) { phase = ''; nextLine = null; return sixth(); }
        const [name, nth] = BEFORE[i++], w = $('.who'); w.innerHTML = `${name}<small>${nth}</small>`; w.className = 'who'; void w.offsetWidth; w.className = 'who on';
        P2.classList.toggle('flip', i % 2 === 0); P2.classList.remove('punch'); void P2.offsetWidth; P2.classList.add('punch');
        shakeSnd(); camFlash(i % 2 === 0); nextLine = go; go.t = setTimeout(go, 1300); T.push(go.t); };
      const q = $('.q'); q.innerHTML = '<small>누를 때마다 다음 정상</small>'; q.className = 'q on'; at(2.5, () => q.className = 'q');
      go(); }

    // ── 3. 여섯 번째: 화면이 느려지고, 비서관이 귀에 대고 속삭인다
    function sixth() { P2.classList.remove('rush', 'flip', 'punch'); photo(1); P1.classList.add('far'); R.classList.add('slow'); duck(.08, .85, .8); heartbeat();
      lines([
        ['여섯 번째. 한국 대통령.', () => { step(); at(.7, step); at(1.4, step); }, 3.2],
        ['비서관: (귀에 대고) ……회담 일정은 없습니다.', null, 3.4, 'whisper'],
        ['(그가 오른손을 내민다.)', () => { P1.classList.remove('far'); R.classList.remove('slow'); duck(.35, 1, .5); }, 2],
      ], offer); }

    // ── 4. 악수: 바깥 고리가 좁혀 들어와 겹치는 순간 「지금」. 누르고 있는 동안 이어진다
    let holding = false, done = false, t0 = 0, beat = null, wait = null, raf = null;
    let pumps = 0, lastY = null, dirY = 0, accY = 0, pumpOff = 0, gripLoose = 0, pumpWarned = false, gx = 44, gy = 53;
    function offer() { say(''); const q = $('.q'); q.innerHTML = '<small>숫자는 보이지 않는다 · 셔터와 심장 소리로 감을 잡으세요 · 스페이스바도 됨</small>'; q.className = 'q on';
      RD.className = 'ready on'; at(1.4, () => { if (!holding && !done) { RD.classList.add('go'); tone(880, .12, .18); } });
      H.style.display = 'block'; wait = setTimeout(() => { if (alive() && !holding && !done) finish(null); }, 8000); }
    function gripAt(e) { const r = R.getBoundingClientRect(); if (e && e.clientX != null) { gx = (e.clientX - r.left) / r.width * 100; gy = (e.clientY - r.top) / r.height * 100; } G.style.left = gx + '%'; G.style.top = gy + '%'; }
    function gripBeat(t) { G.classList.remove('beat'); void G.offsetWidth; G.classList.add('beat'); G.classList.toggle('danger', t >= 7);
      G.querySelector('b').textContent = t < 4 ? '꾹' : t < 7 ? '꾸욱' : '꾸우욱'; }
    function pump(dy) { if (!holding) return; pumpOff = Math.max(-2.2, Math.min(2.2, pumpOff + dy * .08));
      const d = Math.sign(dy); if (d && d !== dirY) { if (Math.abs(accY) > 18) { pumps++; shutter(); G.classList.add('squash'); setTimeout(() => G.classList.remove('squash'), 120);
        if (pumps === 8 && !pumpWarned) { pumpWarned = true; cue('(너무 힘차게 흔든다. 그가 당황한 눈치다.)', 'warn'); } } dirY = d; accY = 0; }
      accY += dy; }
    function press(e) {
      if (done || holding || H.style.display !== 'block') return;
      clearTimeout(wait); holding = true; t0 = performance.now(); pumps = 0; pumpOff = 0; dirY = 0; accY = 0; pumpWarned = false; gripLoose = 0;
      $('.q').className = 'q'; RD.className = 'ready'; photo(2); P1.classList.add('hold'); P2.classList.add('hold'); $('.vig').classList.add('on');
      const r = R.getBoundingClientRect(), g = document.createElement('div'); g.className = 'grip';
      g.style.left = ((e && e.clientX ? e.clientX - r.left : r.width * .44) / r.width * 100) + '%'; g.style.top = ((e && e.clientY ? e.clientY - r.top : r.height * .53) / r.height * 100) + '%';
      R.appendChild(g); setTimeout(() => g.remove(), 600); burst(5); gripAt(e); G.className = 'gripUI on'; G.querySelector('b').textContent = '꾹'; camFlash(true); heartbeat();
      $('.pump').classList.add('on'); setTimeout(() => $('.pump').classList.remove('on'), 2600);
      let n = 0, ci = 0, nextBeat = 1;
      beat = setInterval(() => { if (!alive()) return clearInterval(beat); n++; shutter(); camFlash(n % 4 === 0); if ((performance.now() - t0) / 1000 >= 15) release(true); }, 1000);
      const img = P2.querySelector('img');
      const loop = () => { if (!holding || !alive()) return; const t = (performance.now() - t0) / 1000; if (t >= 15) return release(true);
        if (t >= nextBeat) { heartbeat(); gripBeat(t); nextBeat += t < 10 ? 1 : t < 13 ? .7 : .5; }   // 10초를 넘기면 심장이 빨라진다
        while (ci < CUES.length && t >= CUES[ci][0]) { cue(CUES[ci][1], CUES[ci][2]); ci++; }
        if (Math.random() < .03 + Math.min(.09, t * .006)) burst(1 + (Math.random() < t / 20 ? 1 : 0));
        gripLoose = t < 7.4 ? 0 : Math.min(1, (t - 7.4) / 4);
        const zoom = 1.04 + Math.min(.2, t * .014), shake = t > 10 ? (Math.random() - .5) * Math.min(.6, (t - 10) * .12) : 0; pumpOff *= .9;
        img.style.animation = 'none'; img.style.transform = `translate(${gripLoose * 1.6 + shake}%, ${pumpOff + shake}%) scale(${zoom})`;
        const k = Math.min(1, t / 7), c = (a, b) => Math.round(a + (b - a) * k); G.style.setProperty('--c', `rgb(255,${c(255, 58)},${c(255, 48)})`);   // 흰색에서 7초에 걸쳐 빨강으로
        $('.tint').style.opacity = t > 10 ? Math.min(.75, (t - 10) * .18) : 0;
        raf = requestAnimationFrame(loop); };
      raf = requestAnimationFrame(loop); }
    function release(forced) { if (!holding || done) return; holding = false; clearInterval(beat); cancelAnimationFrame(raf);
      if (G.classList.contains('on')) { G.className = 'gripUI'; const l = document.createElement('div'); l.className = 'letgo'; l.style.left = gx + '%'; l.style.top = gy + '%'; R.appendChild(l); setTimeout(() => l.remove(), 550); }
      $('.tint').style.opacity = 0; $('.cue').className = 'cue'; $('.pump').classList.remove('on');
      const im = P2.querySelector('img'); im.style.transition = 'transform .6s ease-out'; im.style.transform = 'scale(1.04)'; setTimeout(() => { im.style.transition = ''; }, 700);
      finish((performance.now() - t0) / 1000, forced); }

    // ── 5. 판정: 비서관 반응만. 결산 화면 없음
    function finish(sec, forced) {
      RD.className = 'ready'; done = true; clearTimeout(wait); clearInterval(beat); P1.classList.remove('hold'); P2.classList.remove('hold'); H.style.display = 'none'; $('.q').className = 'q'; $('.vig').classList.remove('on');
      let L, d, fic = true, news = '', flags = [];
      if (sec === null)              { L = [['(손을 내밀지 못했다. 그의 손이 허공에 머문다.)'], ['(셔터가 한꺼번에 터진다.)', () => camFlash(true)], ['비서관: ……총리님?']]; d = 3; }
      else if (forced || sec >= 15)  { L = [['(손을 놓지 못한다. 나도 모르게 다른 팔이 벌어진다.)', () => { P2.classList.add('hug'); camFlash(true); burst(8); }], ['비서관: (사이로 몸을 밀어 넣으며) 총리님! 사진 찍히고 있습니다.', () => camFlash(true)], ['(비서관이 두 사람을 떼어 놓는다.)']]; d = 4; flags.push('g20-long'); }
      else if (sec >= 12)            { L = [['비서관: 수상님, 웬일로 그렇게 오래……']]; d = 3; flags.push('g20-long'); }
      else if (sec >= 9)             { L = [['비서관: ……조금 길었습니다.']]; d = 0; }
      else if (sec >= 7)             { L = [['비서관: 예정대로입니다.']]; d = 0; fic = false; }
      else if (sec >= 5)             { L = [['비서관: ……네.']]; d = 0; }
      else                           { L = [['(손이 먼저 빠졌다.)'], ['나: ……너무 짧았나.']]; d = 1; news = '아베, 문 대통령 외면'; }
      const tag = document.getElementById('tag'); if (tag) { tag.textContent = fic ? '가상 전개' : '실제 기록'; tag.className = fic ? 'fiction' : ''; }
      if (pumps >= 8 && sec !== null) { d += 1; L.push(['(기자단) ……엄청 흔드네.']); if (tag) { tag.textContent = '가상 전개'; tag.className = 'fiction'; } }
      lines(L.map(([t, f]) => [t, f, 2.8]), () => at(.4, () => { crowd(false); say(''); o.done({ d, news, flags, sec }); }));
    }

    // ── 입력: 마우스·터치(누르고 있기)·스페이스바·↑↓
    H.addEventListener('pointerdown', e => { e.preventDefault(); e.stopPropagation(); try { H.setPointerCapture(e.pointerId); } catch (_) {} lastY = e.clientY; press(e); });
    H.addEventListener('pointermove', e => { if (holding) gripAt(e); if (lastY != null) pump(e.clientY - lastY); lastY = e.clientY; });
    H.addEventListener('pointerup', () => release(false)); H.addEventListener('pointercancel', () => release(false));
    H.addEventListener('contextmenu', e => e.preventDefault()); H.addEventListener('click', e => e.stopPropagation());
    const kd = e => { if (!alive()) return off();
      if (e.code === 'Space') { e.preventDefault(); e.stopImmediatePropagation(); if (e.repeat) return; if (H.style.display === 'block') press(); else nextLine && nextLine(); }
      if (e.code === 'ArrowUp' || e.code === 'ArrowDown') { e.preventDefault(); pump(e.code === 'ArrowUp' ? -30 : 30); } };
    const ku = e => { if (!alive()) return off(); if (e.code === 'Space') { e.preventDefault(); release(false); } };
    const off = () => { clearInterval(watch); document.getElementById('sub')?.removeEventListener('click', subClick); document.removeEventListener('keydown', kd, true); document.removeEventListener('keyup', ku, true); T.forEach(clearTimeout); clearInterval(beat); cancelAnimationFrame(raf); crowd(false); };
    document.addEventListener('keydown', kd, true); document.addEventListener('keyup', ku, true);
    const watch = setInterval(() => { if (!alive()) off(); }, 500);   // 중간에 메뉴로 나가면(장면이 지워지면) 소리·입력을 정리
    return { remove() { off(); R.classList.add('out'); setTimeout(() => R.remove(), 1000); } };
  }
  return { run };
})();
