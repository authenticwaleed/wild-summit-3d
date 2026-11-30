import platform, shutil, os
from pathlib import Path
root=Path(__file__).resolve().parents[1]
print('OS:',platform.platform(),'CPU:',platform.machine(),'Logical CPUs:',os.cpu_count())
print('Free disk GiB:',round(shutil.disk_usage(root).free/2**30,1))
for t in ['git','python3','blender','adb','java','Unity','unity-editor']:
    print(t,shutil.which(t) or 'not on PATH (may be installed elsewhere)')
for f in ['ProjectSettings/ProjectVersion.txt','Packages/manifest.json']:
    p=root/f; print(f, p.read_text() if p.exists() else 'not found')
for key in ['ANDROID_HOME','ANDROID_SDK_ROOT','JAVA_HOME','UNITY_PATH']:
    print(key,os.environ.get(key,'unset'))
print('Read-only discovery only; license, GPU, RAM, MCP, SDK versions and actual Unity compilation require further checks.')
