using UnityEngine;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        Mesh scanLight;
        Material scanMaterial;
        Transform scanner;
        MeshRenderer scannerBody;
        BeltLoad lastRead;
        BeltScanner.Result result;
        float resultUntil;

        public BeltScanner.Result? ScanResult => scanner && g.s.time < resultUntil ? result : null;

        // One shared draw for the lamp, the optical curtains and their reflection
        // on the belt. The shader uses the local position, so the effect rotates
        // with the gantry, even on a diagonal line.
        void MakeScanner()
        {
            scanner = Place("beltScanner", Vector3.zero);
            scannerBody = scanner.GetComponent<MeshRenderer>();
            scanMaterial = new Material(Resources.Load<Shader>("ScanLight"));
            scanLight = LineMesh("Optical reader", scanMaterial, scanner);
            Color32 white = Color.white;
            void Horizontal(float y, float w, float d) =>
                Bar(new Vector3(-w,y,-d),new Vector3(w,y,-d), Vector3.forward*(2*d), white);
            Horizontal(1.727f, .4f, .095f);
            Horizontal(.012f, .54f, .76f);
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * .178f;
                Bar(new Vector3(-.56f,.02f,z),new Vector3(.56f,.02f,z),Vector3.up*1.43f,white);
                float x = side * .546f;
                Bar(new Vector3(x,.02f,-.66f),new Vector3(x,.02f,.66f),Vector3.up*1.39f,white);
            }
            UploadLine(scanLight);
        }

        void PositionScanner()
        {
            if (line.Count == 0 || line[0].receiver != -1)
            {
                if (scanner) scanner.gameObject.SetActive(false);
                lastRead = null;
                resultUntil = 0;
                return;
            }
            if (!scanner) MakeScanner();
            scanner.gameObject.SetActive(true);
            var belt = line[0];
            scanner.SetPositionAndRotation(Vector3.Lerp(belt.input,belt.output,BeltScanner.Gate),belt.actor.rotation);
            scannerBody.sharedMaterial = belt.moving ? ghost : mat;
        }

        void ScannerFrame(BeltLoad passing, BeltLoad outgoing)
        {
            if (!scanner || !scanner.gameObject.activeSelf) return;
            bool connected = line[0].linked && scannerBody.sharedMaterial != ghost;
            if (!connected) { lastRead = null; resultUntil = 0; }
            else if (outgoing != null && outgoing != lastRead)
            {
                lastRead = outgoing;
                result = BeltScanner.Read(outgoing);
                resultUntil = g.s.time + 1.12f;
            }
            bool visible = connected && g.Lit(Conveyor.Position(g));
            // No independent timer for the sweep. Its phase is recovered from
            // the saved position, including on fast belts and when paused.
            float sweep = !visible || passing == null ? -1 :
                .5f + (passing.progress - BeltScanner.Gate) / (2 * BeltScanner.Radius);
            Color lamp = !connected ? new Color32(255,124,46,255) :
                sweep >= 0 && sweep < .5f ? Color.white :
                ScanResult.HasValue ? result.color : new Color32(45,244,235,255);
            scanMaterial.SetColor("_Lamp",lamp);
            scanMaterial.SetFloat("_Sweep",sweep);
            scanMaterial.SetFloat("_Visibility",visible || !g.Night ? 1 : 0);
        }
    }
}
