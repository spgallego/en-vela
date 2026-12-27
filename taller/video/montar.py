"""Junta imagen y sonido en el mp4 que se publica, con la mezcla medida por Cinetic Studio (github.com/Leonxlnx/cinetic).

    python montar.py RUTA_A_CINETIC cruda.mkv mezcla.wav en-vela.mp4
"""
import subprocess as sp
import sys
from pathlib import Path

import numpy as np
from scipy.io import wavfile

cinetic, cruda, wav, salida = sys.argv[1:5]
sys.path.insert(0, str(Path(cinetic) / "skills/cinetic-studio/scripts"))
import stage as st  # noqa: E402

muda = Path(salida).with_suffix(".muda.mp4")
# Un grano casi invisible para que los degradados oscuros no hagan escalones
sp.run(["ffmpeg", "-v", "error", "-y", "-i", cruda, "-vf", "noise=c0s=3:c0f=t,scale=in_range=full:out_color_matrix=bt709:out_range=tv:flags=accurate_rnd+full_chroma_int,format=yuv420p,setsar=1,setparams=range=tv:color_primaries=bt709:color_trc=bt709:colorspace=bt709",
        "-c:v", "libx264", "-preset", "slow", "-crf", sys.argv[5] if len(sys.argv) > 5 else "17", "-tune", "animation", "-aq-mode", "3", "-profile:v", "high", "-g", "120", "-color_primaries", "bt709", "-color_trc", "bt709", "-colorspace", "bt709", "-color_range", "tv", "-movflags", "+faststart", str(muda)], check=True)
_, x = wavfile.read(wav)
print(st.finish(str(muda), salida, len(x) / 48000, 60, x.astype(np.float32), fade=.4))
muda.unlink()
