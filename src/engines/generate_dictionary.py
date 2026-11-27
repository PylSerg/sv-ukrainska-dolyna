"""Extract only words occurring in translated localization values; no external dictionary."""
import zipfile,json,re,collections,pathlib,sys
p=pathlib.Path(__file__).resolve().parent
with zipfile.ZipFile(sys.argv[1]) as z:
    d=json.loads(z.read(next(n for n in z.namelist() if n.endswith('/content.json'))))
words=collections.Counter()
def walk(x):
    if isinstance(x,str):
        words.update(w.lower() for w in re.findall(r"(?<![\w'’ʼ-])[А-Яа-яҐґЄєІіЇї]+(?![\w'’ʼ-])",x) if len(w)>=4 and not w.isupper())
    elif isinstance(x,list):
        for y in x:walk(y)
    elif isinstance(x,dict):
        for y in x.values():walk(y)
for c in d['Changes']:
    if c.get('Action')=='EditData' and c.get('When',{}).get('Language')=='uk':
        for k in ('Entries','Fields'):walk(c.get(k,{}))
manual={s.replace('-',''):[sum(map(len,s.split('-')[:i])) for i in range(1,len(s.split('-')))] for s in (p/'manual_words.txt').read_text().splitlines()}
vowels=set('аеєиіїоуюя'); consonants=set('бвгґджзклмнпрстфхцчшщ')
# A conservative approximation: allow cuts inside consonant clusters only.
# Do not infer a cut inside a plausible prefix or between the first consonants
# of its root. Manual entries override heuristics. Morphology is not fully known.
prefixes=('без','від','над','під','перед','понад','попід','поза','роз','через','най','об','од','під','ви','до','за','на','по','при','про','пере','не','у','в','з','с')
def valid(w,i):
    return (2<=i<=len(w)-2 and any(c in vowels for c in w[:i])
        and any(c in vowels for c in w[i:]) and w[i] not in 'ьй'
        and w[i-1:i+1] not in ('дж','дз','йо','ьо'))
def cluster(w,i):
    if not valid(w,i) or w[i-1] not in consonants | {'ь','й'} or w[i] not in consonants:
        return False
    # Preserve a possible prefix before a consonant; do not tear off its
    # initial root consonant(s). This intentionally misses some valid cuts.
    for prefix in prefixes:
        n=len(prefix)
        if n>=2 and w.startswith(prefix) and n<len(w) and w[n] in consonants:
            j=n
            while j<len(w) and w[j] not in vowels: j+=1
            if n-1==i or n<i<=j: return False
    # Avoid leaving identical consonants together at the edge of the cut.
    if i>=2 and w[i-2]==w[i-1] or i+1<len(w) and w[i]==w[i+1]: return False
    return True
rows=[]; manualn=0
for w in sorted(words):
    if w in manual:
        offsets=[i for i in manual[w] if valid(w,i)];manualn+=bool(offsets)
    else:
        offsets=[i for i in range(2,len(w)-1) if valid(w,i) and ((w[i-1] in vowels and w[i] in consonants and w[i+1] in vowels) or cluster(w,i))]
    if offsets:rows.append(w+'\t'+','.join(map(str,offsets)))
(p/'dictionary.tsv').write_text('\n'.join(rows)+'\n',encoding='utf-8')
print(len(words),len(rows),manualn)
