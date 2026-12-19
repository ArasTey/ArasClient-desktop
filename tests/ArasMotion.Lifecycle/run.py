"""Run on an isolated test desktop (real display or Xvfb), with synthetic config only.

python3 tests/ArasMotion.Lifecycle/run.py /absolute/path/to/ArasClient/publish [path/to/dotnet]
The published app itself and its backend are not started or modified.
"""
from pathlib import Path
import os
import subprocess
import sys
import tempfile

project = Path(__file__).resolve().parent / 'ArasMotion.Lifecycle.csproj'
app = Path(sys.argv[1]).resolve()
sdk = sys.argv[2] if len(sys.argv) > 2 else 'dotnet'
if not (app / 'ArasClient.dll').is_file():
    raise SystemExit('Expected a framework-dependent build of ArasClient, including deps.json and runtimeconfig.json.')
with tempfile.TemporaryDirectory(prefix='aras-lifecycle-') as temp:
    root = Path(temp)
    bundle = root / 'bundle'
    bundle.mkdir()
    subprocess.run([sdk, 'build', str(project), f'-p:AppOutput={app}',
                    '-p:NuGetAudit=false', '-p:UseSharedCompilation=false',
                    f'-p:BaseIntermediateOutputPath={root}/obj/', f'-p:OutputPath={root}/out/'], check=True)
    for artifact in app.iterdir():
        if artifact.is_file():
            (bundle / artifact.name).symlink_to(artifact)
    (bundle / 'ArasMotion.Lifecycle.dll').symlink_to(root / 'out/ArasMotion.Lifecycle.dll')
    env = os.environ.copy()
    for key, folder in [('HOME','home'), ('XDG_DATA_HOME','data'), ('XDG_CONFIG_HOME','config'),
                        ('XDG_CACHE_HOME','cache'), ('XDG_RUNTIME_DIR','rt'), ('TMPDIR','temp')]:
        path = root / folder
        path.mkdir(mode=0o700)
        env[key] = str(path)
    env.update(ARAS_MOTION_FIXTURE='1', V2RAYN_LOCAL_APPLICATION_DATA_V2='1', GSETTINGS_BACKEND='memory')
    env.pop('ARAS_REDUCED_MOTION', None)
    # Preserve only access to the explicitly supplied isolated test display; all app settings
    # (including our Reduce Motion marker) live under this disposable profile.
    ret = subprocess.run([sdk, 'exec', '--depsfile', str(bundle / 'ArasClient.deps.json'),
                          '--runtimeconfig', str(bundle / 'ArasClient.runtimeconfig.json'),
                          str(bundle / 'ArasMotion.Lifecycle.dll')], env=env, cwd=env['HOME'], timeout=35)
    sys.exit(ret.returncode)
