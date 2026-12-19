using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace LostDrive
{
    public sealed partial class YardView
    {
        Transform panelLight, chargeBar, furnace;
        readonly Transform[] steam = new Transform[4];

        Transform UtilityDetail(Transform parent, string model)
        {
            var detail = models.Create(model).transform;
            detail.SetParent(parent, false);
            var renderer = detail.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (model != "steam") renderer.sharedMaterial = silhouette;
            return detail;
        }

        void PowerFrame()
        {
            // Movers places the facilities when purchased. Indicators are separate
            // from the main mesh so an idle plant stays dark with no new lights.
            if (buildings.TryGetValue("solar", out var rack))
            {
                if (!panelLight) panelLight = UtilityDetail(rack, "panelLight");
                panelLight.gameObject.SetActive(g.Daylight > 0);
            }
            if (buildings.TryGetValue("charger", out var station))
            {
                if (!chargeBar) chargeBar = UtilityDetail(station, "chargeBar");
                chargeBar.gameObject.SetActive(g.Charging);
            }
            if (!buildings.TryGetValue("incinerator", out var plant)) return;
            if (!furnace) furnace = UtilityDetail(plant, "firebox");
            bool hot = g.Burning;
            furnace.gameObject.SetActive(hot);

            // Stack mouth in local coordinates. The exporter mirrors the yard Z axis.
            float time = g.s.time;
            for (int i = 0; i < steam.Length; ++i)
            {
                var puff = steam[i];
                if (!hot)
                {
                    if (puff) puff.gameObject.SetActive(false);
                    continue;
                }
                if (!puff) steam[i] = puff = UtilityDetail(plant, "steam");
                puff.gameObject.SetActive(true);
                float t = Repeat(time * .52f + (float)i / steam.Length, 1);
                float size = (.18f + .28f*t) * (1 - SmoothStep(0, 1, InverseLerp(.66f, 1, t)));
                puff.localScale = new Vector3(size, size * 1.16f, size);
                puff.localPosition = new Vector3(1.084f + t*t*1.29f, 4.39f + t*2.23f,
                    .417f + t*.21f*Sin(time + i*2.4f));
                puff.localRotation = Quaternion.Euler(0, time * 37 + i * 72, 12);
            }
        }
    }
}
