#!/usr/bin/env python3
"""Extract references from the user's Android 1.6.15.3 assembly-store archive."""
import argparse, pathlib, struct, zipfile
import lz4.block
parser=argparse.ArgumentParser()
parser.add_argument("zip"); parser.add_argument("out")
args=parser.parse_args()
out=pathlib.Path(args.out);out.mkdir(parents=True,exist_ok=True)
with zipfile.ZipFile(args.zip) as z:
    paths=[n for n in z.namelist() if n.endswith("/libassemblies.arm64-v8a.blob.so")]
    if len(paths)!=1: raise SystemExit("Expected one ARM64 assembly store")
    blob=z.read(paths[0])
base=blob.find(b"XABA")
if base<0: raise SystemExit("Assembly store signature missing")
magic,version,count,index_count,index_size=struct.unpack_from("<5I",blob,base)
if magic!=0x41424158 or version!=0x80010002 or count>10000 or index_size!=index_count*12:
    raise SystemExit("Unsupported assembly store version")
desc=base+20+index_size
namepos=desc+28*count
required={"StardewValley.dll","MonoGame.Framework.dll","StardewValley.GameData.dll"}
seen=set()
for i in range(count):
    length=struct.unpack_from("<I",blob,namepos)[0]; namepos+=4
    name=blob[namepos:namepos+length].decode("utf-8");namepos+=length
    if name not in required: continue
    idx,offset,size,*rest=struct.unpack_from("<7I",blob,desc+28*i)
    if offset+size>len(blob)-base: raise SystemExit("Invalid data bounds")
    data=blob[base+offset:base+offset+size]
    if data[:4]==b"XALZ":
        unpacked=struct.unpack_from("<I",data,8)[0]
        data=lz4.block.decompress(data[12:],uncompressed_size=unpacked)
    if data[:2]!=b"MZ": raise SystemExit("Invalid managed assembly: "+name)
    (out/name).write_bytes(data)
    seen.add(name)
if seen!=required: raise SystemExit("Missing references: "+str(required-seen))
print("Extracted:",", ".join(sorted(seen)))
