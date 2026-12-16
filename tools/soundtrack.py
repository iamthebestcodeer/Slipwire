"""Offline stereo synth. Run from the repository root with NumPy, SciPy and ffmpeg."""
from functools import lru_cache
from subprocess import run
import numpy as np
from scipy.signal import butter, sosfilt

# BPM, tonic, bass progression, two-bar lead motif, drum style
songs = [
    (148, 38, [0,5,2,6], [7,9,11,9,6,4,5,7,4,2,4,6], 'house'),
    (154, 41, [0,3,5,6], [4,4,7,8,7,4,2,5,6,9,6,5], 'break'),
    (162, 36, [5,6,0,2], [9,11,12,11,9,7,8,6,4,6,7,4], 'rush'),
    (150, 39, [0,6,3,5], [7,4,2,7,6,8,9,5,4,2,3,6], 'half'),
    (168, 40, [0,2,6,5], [2,4,6,7,9,8,11,9,7,4,6,8], 'break'),
    (156, 37, [3,5,0,6], [5,7,10,9,7,5,4,7,8,6,4,3], 'house'),
    (174, 42, [0,5,3,6], [11,7,9,6,4,7,5,8,10,9,8,4], 'rush'),
    (158, 35, [5,3,0,6], [9,5,4,7,8,10,11,9,7,8,6,4], 'half'),
    (176, 38, [0,6,5,3], [7,11,9,12,11,8,6,4,7,10,9,5], 'break'),
    (180, 40, [0,3,6,5], [4,7,9,11,13,11,12,9,7,6,4,6], 'rush'),
    (153, 36, [2,6,0,3], [7,8,11,9,7,6,4,6,9,6,8,11], 'break'),
    (164, 40, [3,6,0,5], [2,7,4,8,6,4,5,9,8,7,6,3], 'house'),
    (172, 38, [0,5,6,3], [4,6,9,8,11,7,4,7,8,9,7,5], 'rush'),
    (155, 42, [0,3,6,2], [9,4,6,5,7,11,10,8,5,7,4,2], 'half'),
    (178, 35, [5,2,0,6], [7,4,6,9,10,7,9,11,12,7,8,4], 'break'),
    (166, 37, [3,5,6,0], [11,8,6,4,9,7,4,6,8,10,7,9], 'house'),
    (160, 41, [6,3,5,0], [4,5,7,5,8,5,9,6,10,9,6,4], 'half'),
    (184, 39, [0,2,5,6], [7,6,4,3,7,6,9,12,11,8,7,5], 'rush'),
    (170, 36, [5,6,2,0], [9,8,7,6,9,11,10,7,5,3,6,7], 'break'),
    (182, 42, [3,0,6,5], [11,7,4,7,11,13,12,9,11,8,9,6], 'rush'),
    (156, 40, [2,0,6,3], [4,8,7,11,9,5,8,7,10,9,6,8], 'half'),
    (175, 35, [0,5,2,3], [7,9,6,8,11,12,9,7,4,6,8,4], 'house'),
    (168, 39, [6,5,3,0], [9,6,5,8,11,9,7,11,9,12,7,6], 'break'),
    (180, 37, [0,2,3,6], [4,6,8,9,11,8,7,4,5,9,8,7], 'rush'),
    (162, 38, [3,6,5,0], [2,5,4,6,7,10,11,7,5,3,6,4], 'half'),
    (186, 41, [5,0,6,2], [9,11,8,7,4,6,5,8,10,6,9,11], 'break'),
    (174, 36, [0,3,2,5], [7,4,6,8,9,11,10,7,4,5,8,9], 'house'),
    (188, 40, [6,0,5,3], [6,9,11,7,6,4,3,6,10,8,9,7], 'rush'),
    (178, 38, [3,5,0,2], [5,7,9,12,10,7,9,4,8,6,9,5], 'break'),
    (192, 36, [0,6,3,5], [7,11,12,13,11,9,8,6,11,9,7,4], 'rush'),
]
sr = 44100
sin, tau = np.sin, 2*np.pi

def render(index, bpm, key, progression, hook, style):
    rng = np.random.default_rng(100 + index)
    step = round(15*sr/bpm)
    size = step*512
    drums = np.zeros((size,2))
    synth = np.zeros_like(drums)
    duck = np.ones(size)
    def put(beat, audio, gain=1, pan=0, bus=synth):
        start = round(beat*step) % size
        end = min(size-start,len(audio))
        sound = audio[:,None]*[gain*(1-pan),gain*(1+pan)]
        bus[start:start+end] += sound[:end]
        bus[:len(audio)-end] += sound[end:]

    def note(degree):
        return key + 12*(degree//7) + [0,2,3,5,7,8,10][degree%7]

    @lru_cache(None)
    def voice(midi, length, kind):
        t = np.arange(round(length*step))/sr
        p = tau*440*2**((midi-69)/12)*t
        env = np.minimum(1,t*280)*np.minimum(1,(t[-1]-t)*65)
        if kind == 'bass':
            growl = 1.3 + sin(tau*t*bpm/30) if style=='half' else 1.1*np.exp(-9*t)
            return env*(.55*sin(p)+.45*np.tanh(2*sin(2*p+growl*sin(3*p))))
        if kind == 'arp':
            return env*sin(p+1.7*np.exp(-15*t)*sin(2*p))*np.exp(-11*t)
        if kind == 'lead':
            p = p + .13*sin(32*t) - 1.6*np.exp(-65*t)
            tone = sin(p+.65*sin(p))+.45*sin(2.005*p)+.28*sin(2.995*p)
            if index%3==1: tone += .39*sin(4*p+sin(2*p))
            if index%3==2: tone += .6*sin(.5*p)
            return env*np.tanh(1.35*tone)*(.72+.28*np.exp(-12*t))
        return env*sum(sin(h*p)/h for h in range(1,9))

    t = np.arange(4*step)/sr
    noise = rng.standard_normal(len(t))
    bright = sosfilt(butter(3,6500,fs=sr,btype='highpass',output='sos'),noise)
    kick = np.tanh(1.7*sin(tau*(49*t+2.9*(1-np.exp(-63*t)))))*np.exp(-10*t)+.22*noise*np.exp(-400*t)
    clap = .42*sin(tau*(182*t+.46*(1-np.exp(-95*t))))*np.exp(-27*t)+.24*noise*np.exp(-16*t)
    clap += np.roll(clap,430)*.36+np.roll(clap,960)*.24
    hat = bright*np.exp(-36*t)
    for b in range(32):
        a = 16*b
        root = progression[b%4]
        drop = b in range(8,16) or b>=24
        breakbeat = 16<=b<20
        build = b in (6,7,22,23)
        kicks = {'house':[0,4,8,12],'break':[0,3,10],'half':[0,6,11],'rush':[0,4,8,12,14]}[style]
        if breakbeat: kicks = [0] if b%2==0 else []
        if build: kicks = [0,4,8]
        for j in kicks:
            put(a+j,kick,.96,bus=drums)
            k = (a+j)*step
            duck[k:k+2*step] *= 1-.91*np.exp(-16*t[:2*step])
        for j in ([8] if style=='half' or breakbeat else [4,12]):
            put(a+j,clap,1,bus=drums)
        if not breakbeat:
            for j in range(16):
                if j%2==0 or drop:
                    put(a+j,hat,.125 if j%4==2 else .047,(-1)**j*.3,drums)
        if build or b%8==7:
            for j in range(8,16,1 if b%2 else 2):
                put(a+j,clap,(j-6)*.062,bus=drums)
        if b%8==0: put(a,bright*np.exp(-6*t),.16,bus=drums)
        for chord in (root,root+2,root+4):
            for pan in (-.5,.5):
                put(a,voice(note(chord)+12+pan*.14,15.9,'saw'),.046 if drop else .034,pan)
        bass = {'house':[0,2,6,10,13,15],'break':[0,3,6,9,11,14],
                'half':[0,5,8,11,14],'rush':[0,2,5,7,10,12,14]}[style]
        if not breakbeat:
            for j,k in zip(bass,bass[1:]+[16]):
                if build and j>9: break
                put(a+j,voice(note(root)-(0 if j==15 else 12),k-j-.12,'bass'),.44)
        for j in range(0,16,1 if drop and index%2 else 2):
            deg = root + [0,2,4,7,4,2,7,4][(j*(index%3+1)+j//2)%8]
            put(a+j,voice(note(deg)+24,1.9,'arp'),.098,.54*sin(j))
        rhythm = [[0,3,6,8,11,14],[0,2,5,7,10,13],[0,3,5,9,11,13]][index%3]
        if b<16 or b>=20:
            for i,j in enumerate(rhythm):
                if build and j>=12: break
                deg = hook[i+6*(b%2)]
                if b%4==3 and i>2: deg = [6,4,7][i-3]
                if b>=24 and i in (2,4): deg += 2
                length = (rhythm+[16])[i+1]-j-.2
                x = voice(note(deg)+12,length,'lead')
                put(a+j,x,.205 if drop else .16)
                put(a+j+3,x,.058,-.6)
                put(a+j+6,x,.029,.65)
                if drop: put(a+j,voice(note(deg),length,'lead'),.095)
        if b in (6,22):
            u = np.arange(32*step)/sr
            rise = u/u[-1]
            put(a, (.055*rng.standard_normal(len(u))+.095*sin(tau*(150*u+125*u*u)))*rise**2)
    mix = drums + synth*duck[:,None]
    mix = np.tanh(mix*1.37)*.88
    run(['ffmpeg','-v','error','-y','-f','f32le','-ar',str(sr),'-ac','2','-i','-',
         '-c:a','libvorbis','-q:a','5',f'assets/music/{index+1:02}.ogg'],input=mix.astype('<f4').tobytes(),check=True)
    print(index+1,bpm,flush=True)

if __name__ == '__main__':
    for i, song in enumerate(songs):
        render(i,*song)
