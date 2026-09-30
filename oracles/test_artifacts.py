"""Python stdlib tests of package integrity and independent mathematical/record oracles.
These DO NOT execute C#, compile Unity, run EditMode, simulate native UI, or certify a player.
"""
import copy, hashlib, json, math, pathlib, re, struct, unittest, uuid, xml.etree.ElementTree as ET
from golden_reference import h, uniform, seed_vectors, ledger, select
from record_checks import canonical, digest, load_envelope, require_complete, check_ack, resolve
ROOT=pathlib.Path(__file__).resolve().parents[1]

class ArtifactIntegrity(unittest.TestCase):
    def test_original_input_hashes(self):
        for line in (ROOT/'provenance/INPUTS.sha256').read_text().splitlines():
            expected,name=line.split('  ',1);self.assertEqual(hashlib.sha256((ROOT/'provenance'/name).read_bytes()).hexdigest(),expected,name)
    def test_precode_golden_files_are_unchanged(self):
        for line in (ROOT/'golden/SHA256SUMS').read_text().splitlines():
            expected,name=line.split('  ',1);self.assertEqual(hashlib.sha256((ROOT/'golden'/name).read_bytes()).hexdigest(),expected,name)
        self.assertEqual(json.loads((ROOT/'golden/seed-vectors.json').read_text()),seed_vectors())
        self.assertEqual(json.loads((ROOT/'golden/seed-ledger-qa-001.json').read_text()),ledger())
    def test_hash_framing_hand_equivalence_and_distinctions(self):
        parts=('popmem.seed.v1','a','bc');framed=b''.join(len(x.encode()).to_bytes(4,'big')+x.encode() for x in parts)
        self.assertEqual(h('a','bc'),hashlib.sha256(framed).hexdigest());self.assertNotEqual(h('a','bc'),h('ab','c'));self.assertNotEqual(h('é'),h('e\u0301'))
        self.assertEqual(uniform('0'*64),0);self.assertEqual(uniform('f'*64),1-2**-53)
    def test_hand_categorical_boundary_oracle(self):
        for draw,expected in [(0,0),(.24999999999999997,0),(.25,1),(.7499999999999999,1),(.75,2),(.9999999999999999,2)]:self.assertEqual(select([.25,.5,.25],draw),expected)
        for draw in [0,.5,.9999999999999999]:self.assertEqual(select([0,1,0],draw),1)
    def test_sigmoid_analytic_reference_not_csharp(self):
        for s,expected in [(35,.1),(40,.5),(45,.9)]:self.assertAlmostEqual(1/(1+math.exp(-2*math.log(9)*(s-40)/10)),expected,places=12)
    def test_canonical_hand_encoding_oracle(self):
        self.assertEqual(canonical({'z':-0.0,'values':[.1,1.0],'a':'é'}),'{"a":"\\u00e9","values":[0.10000000000000001,1],"z":0}')
    def test_meta_guids_are_unique_and_scene_bindings_resolve(self):
        paths=[p for p in (ROOT/'Assets').rglob('*') if not p.name.endswith('.meta')];seen={}
        for p in paths:
            meta=pathlib.Path(str(p)+'.meta');self.assertTrue(meta.is_file(),str(meta))
            match=re.search(r'^guid: ([a-f0-9]{32})$',meta.read_text(),re.M);self.assertIsNotNone(match,str(meta));guid=match.group(1)
            self.assertNotIn(guid,seen);seen[guid]=p;self.assertEqual(guid,uuid.uuid5(uuid.NAMESPACE_URL,'popmem-candidate:'+p.relative_to(ROOT).as_posix()).hex)
        for scene in (ROOT/'Assets/Popmem/Scenes').glob('*.unity'):
            for guid in re.findall(r'm_Script: \{fileID: 11500000, guid: ([a-f0-9]{32}), type: 3\}',scene.read_text()):self.assertTrue(seen[guid].suffix=='.cs')
    def test_fixture_source_stamp_is_exact_not_a_render_certificate(self):
        doc=json.loads((ROOT/'provenance/FIXTURE_SOURCE_STAMP.json').read_text());blob=b''
        for row in sorted(doc['files'],key=lambda x:x['path']):
            data=(ROOT/row['path']).read_bytes();self.assertEqual(hashlib.sha256(data).hexdigest(),row['sha256']);name=row['path'].encode();blob+=struct.pack('>I',len(name))+name+struct.pack('>I',len(data))+data
        self.assertEqual(hashlib.sha256(blob).hexdigest(),doc['scene_sha256'])
        self.assertEqual(json.loads((ROOT/'Assets/Popmem/Resources/FixtureStamp.json').read_text())['scene_sha256'],doc['scene_sha256'])
    def test_assembly_direction_and_package_pin_consistency(self):
        asm={json.loads(p.read_text())['name']:json.loads(p.read_text()) for p in (ROOT/'Assets').rglob('*.asmdef')}
        self.assertTrue(asm['Popmem.Domain']['noEngineReferences']);self.assertEqual(asm['Popmem.Domain']['references'],[])
        self.assertTrue(asm['Popmem.Application']['noEngineReferences']);self.assertEqual(asm['Popmem.Application']['references'],['Popmem.Domain'])
        for name,data in asm.items():
            if name not in ('Popmem.Editor',):self.assertNotIn('Popmem.Editor',data['references'])
        pins=json.loads((ROOT/'Packages/manifest.json').read_text())['dependencies'];lock=json.loads((ROOT/'Packages/packages-lock.json').read_text())['dependencies']
        for name,version in pins.items():self.assertEqual(lock[name]['version'],version)
        self.assertEqual(pins['com.unity.inputsystem'],'1.14.2');self.assertEqual(pins['com.unity.test-framework'],'1.4.6');self.assertEqual(pins['com.unity.nuget.newtonsoft-json'],'3.2.2')
    def test_native_ui_asset_structure_and_explicit_dummy_labels(self):
        path=ROOT/'Assets/Popmem/Resources/FixtureUI.uxml';ET.parse(path);self.assertIn('DUMMY QA — NOT A STUDY PLAYER',path.read_text())
        source=(ROOT/'Assets/Popmem/UnityAdapters/FixturePresenter.cs').read_text();self.assertIn('multiline=true',source);self.assertNotIn('OnGUI(',source)
        actions=json.loads((ROOT/'Assets/Popmem/Resources/FixtureInput.inputactions').read_text());ui=next(x for x in actions['maps'] if x['name']=='UI')
        self.assertTrue({'Navigate','Submit','Cancel','Point','Click'}.issubset({a['name'] for a in ui['actions']}))
    def test_every_nunit_template_records_oracle_requirement_and_provenance(self):
        methods=[]
        pattern=r'(?P<attrs>(?:\s*\[[^\n]*\]\s*)+)\s*public\s+(?:void|IEnumerator)\s+(?P<method>\w+)\s*\('
        for file in (ROOT/'Assets/Popmem/Tests').rglob('*.cs'):
            for match in re.finditer(pattern,file.read_text()):
                attrs=match['attrs']
                if not re.search(r'\[(?:Test|TestCase|UnityTest)(?:[,\](])',attrs):continue
                self.assertIn('Property("Oracle",',attrs,match['method']);self.assertIn('Property("Requirement",',attrs,match['method']);self.assertEqual(sum('Category("'+c+'")' in attrs for c in ['SharedRequired','AstraAdded']),1,match['method']);methods.append(match['method'])
        self.assertGreater(len(methods),0);self.assertEqual(len(methods),len(set(methods)))
    def test_synthetic_examples_hashes_and_semantics_not_player_evidence(self):
        directory=ROOT/'examples/synthetic-v1';provenance=json.loads((directory/'EXAMPLE_PROVENANCE.json').read_text());self.assertIn('NOT UNITY EXECUTION',provenance['scope'])
        root=directory/'authored-store';journal,outer=load_envelope(root/'profile.json');require_complete(journal)
        c=journal['checkpoint'];world=resolve(root,c['world']);drive=resolve(root,c['drive']);resolve(root,c['day']);probe=resolve(root,c['probe'])
        self.assertEqual(drive['content_id'],digest(drive['content']));self.assertEqual(probe['prompts'],json.loads((ROOT/'golden/assay-1-v1.json').read_text())['prompts'])
        for item in journal['outbox']:check_ack(item);resolve(root,item['payload'])
        self.assertTrue(all(not e['criterion_eligible'] for e in c['exposures']));self.assertEqual(world['route_length_m'],120)
    def test_runtime_code_has_no_vendor_namespace_or_network_client(self):
        for file in (ROOT/'Assets/Popmem').rglob('*.cs'):
            if '/Tests/' in file.as_posix() or '/Editor/' in file.as_posix():continue
            text=file.read_text()
            self.assertIsNone(re.search(r'using\s+(BestHTTP|NWH|HutongGames|Pathfinding|UnityEditor)\b',text),str(file))
            self.assertNotIn('new HttpClient(',text);self.assertNotIn('UnityWebRequest.',text);self.assertNotIn('UnityEngine.Random.',text)
if __name__=='__main__':unittest.main(verbosity=2)
