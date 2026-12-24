import numpy as np, wave, os, sys
SR = 44100
OUT = sys.argv[1]
rng = np.random.default_rng(7)

def t(d): return np.arange(int(SR*d))/SR
def env(n, a=0.005, r=None):
    x = np.ones(n); na = max(1,int(SR*a)); x[:na] = np.linspace(0,1,na)
    if r: nr = min(n,int(SR*r)); x[-nr:] *= np.linspace(1,0,nr)
    return x
def expdec(d, k): return np.exp(-k*t(d))
def lp(x, a):  # one-pole lowpass, a in (0,1): smaller = darker
    y = np.empty_like(x); s = 0.0
    for i,v in enumerate(x): s += a*(v-s); y[i] = s
    return y
def hp(x, a): return x - lp(x, a)
def sine(f, d, ph=0): return np.sin(2*np.pi*f*t(d)+ph)
def sq(f, d): return np.sign(sine(f,d))*0.6
def tri(f, d): return 2/np.pi*np.arcsin(sine(f,d))
def note(m): return 440*2**((m-69)/12)
def norm(x, peak=0.9):
    m = np.max(np.abs(x)); return x if m == 0 else x/m*peak
def save(name, x, peak=0.9, folder="Sfx"):
    x = norm(x, peak)
    data = (np.clip(x,-1,1)*32767).astype(np.int16)
    p = os.path.join(OUT, folder, name+".wav")
    with wave.open(p,'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(data.tobytes())
    print(p, round(len(x)/SR,2),"s")
def mix(*parts):
    n = max(len(p) for p in parts); y = np.zeros(n)
    for p in parts: y[:len(p)] += p
    return y
def at(x, sec, total):
    y = np.zeros(int(SR*total)); i = int(SR*sec); n = min(len(x), len(y)-i); y[i:i+n] += x[:n]; return y

# ---- footsteps (player) : 4 variants
for k in range(4):
    d = 0.12
    n = rng.standard_normal(int(SR*d))
    thump = sine(90+15*k, d)*expdec(d, 45)
    scuff = lp(n, 0.25+0.05*k)*expdec(d, 60)
    save(f"step_{k+1}", thump*0.8 + scuff*1.2, 0.8)

# ---- coin throw (whoosh)
d=0.22; n=rng.standard_normal(int(SR*d)); e=np.sin(np.pi*t(d)/d)**2
save("coin_throw", hp(lp(n,0.35),0.05)*e, 0.6)

# ---- coin land (metallic clinks)
def clink(d=0.35):
    return sum(np.sin(2*np.pi*f*t(d))*np.exp(-k*t(d)) for f,k in [(2093,14),(3322,18),(5274,25),(7040,35)])
save("coin_land", mix(clink(), at(clink(0.25)*0.5,0.09,0.4), at(clink(0.2)*0.25,0.16,0.4)), 0.7)

# ---- pickup loot (two-note chime)
def bell(m, d, k=6): return (sine(note(m),d)+0.4*sine(note(m)*2,d)+0.15*sine(note(m)*3,d))*expdec(d,k)*env(int(SR*d))
save("pickup_loot", mix(bell(88,0.35,9), at(bell(95,0.5,7),0.08,0.6)), 0.7)

# ---- keycard (digital 3-note arpeggio)
def blip(m,d): return sq(note(m),d)*env(int(SR*d),0.002,0.02)*0.5
save("pickup_keycard", mix(at(blip(84,0.07),0,0.3), at(blip(88,0.07),0.07,0.3), at(blip(91,0.12),0.14,0.3)), 0.55)

# ---- door open (slide + click)
d=0.45; n=rng.standard_normal(int(SR*d))
slide = lp(n,0.08)*np.sin(np.pi*t(d)/d)
click = at(sine(1200,0.02)*expdec(0.02,200),0.0,d)+at(sine(800,0.03)*expdec(0.03,150),0.40,d)
save("door_open", slide*1.5+click, 0.7)

# ---- door locked (buzz x2)
def buzz(d=0.12): return lp(sq(110,d)+sq(113,d),0.3)*env(int(SR*d),0.003,0.02)
save("door_locked", mix(at(buzz(),0,0.35), at(buzz(),0.17,0.35)), 0.6)

# ---- hit (thump + crunch)
d=0.3; n=rng.standard_normal(int(SR*d))
save("hit", sine(70,d)*expdec(d,14)+lp(n,0.4)*expdec(d,30)*0.7, 0.85)

# ---- caught (descending minor sting)
d=1.4; parts=[]
for i,m in enumerate([69,68,67,63]):
    parts.append(at((sq(note(m),0.45)*0.4+tri(note(m-12),0.45))*env(int(SR*0.45),0.01,0.2), i*0.22, d+0.5))
save("caught", lp(mix(*parts),0.25), 0.8)

# ---- level complete (ascending major jingle)
parts=[]
for i,m in enumerate([72,76,79,84]):
    parts.append(at(bell(m,0.6,5), i*0.13, 1.6))
parts.append(at((bell(72,1.0,3)+bell(76,1.0,3)+bell(79,1.0,3))*0.6, 0.55, 1.6))
save("level_complete", mix(*parts), 0.8)

# ---- laser alarm (siren sweep)
d=1.0; f=700+300*np.sin(2*np.pi*3*t(d)); ph=2*np.pi*np.cumsum(f)/SR
save("laser_alarm", np.sign(np.sin(ph))*0.5*env(int(SR*d),0.01,0.1), 0.5)

# ---- guard alert "!" stinger
d=0.5
st = (sq(note(81),d)*0.4 + sq(note(87),d)*0.3)*expdec(d,7)
save("guard_alert", lp(st,0.35)+at(sine(60,0.2)*expdec(0.2,20),0,d), 0.75)

# ---- guard footsteps loop (for 3D AudioSource), 2 s, 4 heavy steps
d=2.0; y=np.zeros(int(SR*d))
for i in range(4):
    sd=0.15; n=rng.standard_normal(int(SR*sd))
    s = sine(65,sd)*expdec(sd,35)*1.2 + lp(n,0.2)*expdec(sd,40)
    y += at(s, i*0.5, d)
save("guard_steps_loop", y, 0.8)

# ---- music: stealth loop, 112 bpm, 8 bars A minor, seamless
bpm=112; beat=60/bpm; bars=8; L=bars*4*beat; N=int(SR*L)
mus=np.zeros(N)
def put(x, sec):
    i=int(SR*sec)%N; n=len(x)
    if i+n<=N: mus[i:i+n]+=x
    else: k=N-i; mus[i:]+=x[:k]; mus[:n-k]+=x[k:]
bass_pat=[45,45,57,45, 45,48,45,43]   # per 8th, 1 bar = 8 eighths
roots=[45,45,41,43, 45,45,40,40]       # A A F G A A E E
for b in range(bars):
    r=roots[b]
    for e8 in range(8):
        m = r + (bass_pat[e8]-45)
        d=beat/2*0.9
        x = lp(tri(note(m),d)*0.9 + sq(note(m),d)*0.15, 0.15)*env(int(SR*d),0.005,0.05)
        put(x*0.55, (b*4+e8/2)*beat)
    # pad chord (minor triad on root, 2 oct up)
    d=4*beat
    ch = sum(sine(note(r+12+iv),d)+0.3*sine(note(r+12+iv)*2.003,d) for iv in ([0,3,7] if r in (45,40) else [0,4,7]))
    put(ch*np.sin(np.pi*t(d)/d)**0.5*0.12, b*4*beat)
    # ticks (hi-hat) on off-beats, soft kick on 1 and 3
    for q in range(4):
        n=rng.standard_normal(int(SR*0.04))
        put(hp(n,0.6)*expdec(0.04,90)*0.12, (b*4+q+0.5)*beat)
        if q in (0,2): put(sine(55,0.18)*expdec(0.18,22)*0.5, (b*4+q)*beat)
    # sparse melody blips every 2 bars
    if b%2==1:
        for j,m in enumerate([r+24, r+27, r+31]):
            d=beat*0.4
            put(sine(note(m),d)*expdec(d,10)*0.12, (b*4+2+j*0.5)*beat)
save("music_level", mus, 0.7, "Music")

# ---- menu music: slow pad loop, 16 bars at 70 bpm-ish (~13.7s)
beat=60/70; bars=4; L=bars*4*beat; N=int(SR*L); mus=np.zeros(N)
for b,r in enumerate([57,53,55,52]):
    d=4*beat
    ch = sum(sine(note(r+iv),d)+0.4*sine(note(r+iv)*1.004,d) for iv in [0,3,7,12])
    put(ch*np.sin(np.pi*t(d)/d)*0.12, b*4*beat)
    put(lp(tri(note(r-24),d),0.1)*np.sin(np.pi*t(d)/d)*0.35, b*4*beat)
    for j in range(4):
        dd=beat*0.9; m=r+12+[0,7,3,10][j]
        put(sine(note(m),dd)*expdec(dd,4)*0.08, (b*4+j)*beat)
save("music_menu", mus, 0.6, "Music")
