using System;
using System.Collections.Generic;
using UnityEngine;
using DistantLands.Cozy;
using DistantLands.Cozy.Data;

// Ponte minimo tra Game Creator (Invoke Method) e COZY Weather.
// Meteo e ora del giorno sono indipendenti: si combinano chiamando un metodo per ciascuno.
public class WeatherBridge : MonoBehaviour
{
    [Serializable]
    public class WeatherPreset
    {
        public string id;
        public WeatherProfile profile;
        [Tooltip("Secondi di sfumatura verso questo meteo")]
        public float transition = 8f;
    }

    public enum TimeAnchor { Fixed, Sunrise, Sunset }

    [Serializable]
    public class TimePreset
    {
        public string id;
        [Tooltip("Fixed: ora assoluta 0-24. Sunrise/Sunset: ora relativa all'alba o al tramonto del giorno corrente (le ore cambiano con le stagioni)")]
        public TimeAnchor anchor = TimeAnchor.Fixed;
        [Tooltip("Fixed: ora 0-24 (18.5 = 18:30). Sunrise/Sunset: scostamento in ore (negativo = prima)")]
        public float hour = 12f;
        [Tooltip("Secondi per scorrere fino a quell'ora")]
        public float transition = 10f;
    }

    public List<WeatherPreset> weathers = new List<WeatherPreset>();
    public List<TimePreset> times = new List<TimePreset>();
    public string startWeather = "Ev-Sereno";

    void Start()
    {
        var eco = Ecosystem();
        if (eco == null) return;
        eco.weatherSelectionMode = CozyEcosystem.EcosystemStyle.manual;
        var w = weathers.Find(x => Same(x.id, startWeather));
        if (w != null && w.profile != null) eco.SetWeather(w.profile, 0f);
    }

    CozyEcosystem Ecosystem()
    {
        var w = CozyWeather.instance;
        return (w != null && w.weatherModule != null) ? w.weatherModule.ecosystem : null;
    }

    // Richiamabile da Invoke Method con un parametro stringa: l'id del preset.
    public void SetWeather(string id)
    {
        var eco = Ecosystem();
        var p = weathers.Find(x => Same(x.id, id));
        if (eco == null || p == null || p.profile == null)
        {
            Debug.LogWarning("WeatherBridge: meteo non trovato: " + id);
            return;
        }
        eco.SetWeather(p.profile, p.transition);
    }

    public void SetTimeOfDay(string id)
    {
        var w = CozyWeather.instance;
        var t = times.Find(x => Same(x.id, id));
        if (w == null || w.timeModule == null || t == null)
        {
            Debug.LogWarning("WeatherBridge: orario non trovato: " + id);
            return;
        }
        MeridiemTime sunrise, sunset;
        w.timeModule.GetSunTransitTime(out sunrise, out sunset);
        float baseTime = t.anchor == TimeAnchor.Sunrise ? (float)sunrise : t.anchor == TimeAnchor.Sunset ? (float)sunset : 0f;
        float target = Mathf.Repeat(baseTime + t.hour / 24f, 1f);
        float delta = Mathf.Repeat(target - (float)w.timeModule.currentTime, 1f);
        if (delta < 0.0005f) return;
        if (t.transition <= 0f) w.timeModule.currentTime = target;
        else w.timeModule.TransitionTime(delta, t.transition);
    }

    static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    // Scorciatoie senza parametri (usate dai Trigger esistenti)
    public void SetSunny() => SetWeather("Ev-Sereno");
    public void SetRainy() => SetWeather("Ev-Pioggia-Leggera");
    public void SetStorm() => SetWeather("Ev-Temporale-Pesante");
    public void SetFog() => SetWeather("Ev-Nebbia-Pesante");

    // ---------------------------------------------------------------
    // Adattamento delle particelle di COZY a una scena piccola e vista dall'alto
    // ---------------------------------------------------------------
    [Header("Particelle pioggia/neve")]
    [Tooltip("Inclinazione della caduta rispetto alla verticale, in gradi (0 = perpendicolare al piano)")]
    public float tiltDegrees = 30f;
    [Tooltip("Direzione verso cui pende la caduta, in gradi attorno all'asse verticale (0 = +Z, 90 = +X)")]
    public float tiltYaw = 90f;
    [Tooltip("Raggio dell'area da cui nascono le particelle (COZY: 13-15 m, pensato per un mondo grande)")]
    public float spawnRadius = 1.8f;
    [Tooltip("Moltiplicatore della quantita' di particelle rispetto a COZY")]
    public float densityMultiplier = 2f;
    [Tooltip("Moltiplicatore della velocita' di caduta (1 = originale)")]
    public float fallSpeedFactor = 0.4f;
    [Tooltip("Dall'altezza della camera fin sotto il tavolo, in metri")]
    public float fallHeight = 3.2f;

    [Tooltip("Opacita' minima delle gocce/fiocchi (i materiali di COZY sono molto trasparenti: 0.17)")]
    [Range(0f, 1f)] public float dropOpacity = 0.45f;
    [Tooltip("Scala di gocce e fiocchi (larghezza e lunghezza della scia). 1 = dimensioni originali di COZY")]
    public float dropScale = 0.35f;

    [Tooltip("Scala di onde e schizzi d'impatto della pioggia (1 = originali di COZY)")]
    public float splashScale = 0.15f;

    readonly HashSet<int> tuned = new HashSet<int>();

    void OnEnable() { InvokeRepeating(nameof(TuneParticles), 0.5f, 0.5f); }
    void OnDisable() { CancelInvoke(nameof(TuneParticles)); }

    void TuneParticles()
    {
        var w = CozyWeather.instance;
        if (w == null || w.particleFXParent == null) return;
        foreach (var cp in w.particleFXParent.GetComponentsInChildren<CozyParticles>(true))
        {
            if (cp.m_ParticleTypes == null || cp.m_ParticleTypes.Count == 0) continue;
            if (!tuned.Add(cp.GetInstanceID())) continue;
            foreach (var type in cp.m_ParticleTypes)
            {
                var ps = type.particleSystem;
                if (ps == null) continue;
                var vel = ps.velocityOverLifetime;
                var shape = ps.shape;
                // solo i sistemi che "cadono" da un disco (pioggia, neve); nebbia, impatti e simili restano com'erano
                if (!vel.enabled || !shape.enabled || shape.shapeType != ParticleSystemShapeType.Circle) continue;
                if (vel.y.mode != ParticleSystemCurveMode.Constant && vel.y.mode != ParticleSystemCurveMode.TwoConstants) continue;
                float y0 = vel.y.mode == ParticleSystemCurveMode.Constant ? vel.y.constant : vel.y.constantMin;
                float y1 = vel.y.mode == ParticleSystemCurveMode.Constant ? vel.y.constant : vel.y.constantMax;
                float mean = (y0 + y1) * 0.5f * fallSpeedFactor;
                if (mean >= 0f) continue;

                float tilt = tiltDegrees * Mathf.Deg2Rad, yaw = tiltYaw * Mathf.Deg2Rad;
                float side = Mathf.Abs(mean) * Mathf.Tan(tilt);
                vel.y = new ParticleSystem.MinMaxCurve(y0 * fallSpeedFactor, y1 * fallSpeedFactor);
                vel.x = new ParticleSystem.MinMaxCurve(side * Mathf.Sin(yaw), side * Mathf.Sin(yaw));
                vel.z = new ParticleSystem.MinMaxCurve(side * Mathf.Cos(yaw), side * Mathf.Cos(yaw));

                // il disco nasce all'altezza della camera e si sposta controvento, cosi' la caduta inclinata copre la scena
                float drift = Mathf.Tan(tilt) * fallHeight * 0.5f;
                shape.radius = spawnRadius;
                shape.position = new Vector3(-drift * Mathf.Sin(yaw), 0f, -drift * Mathf.Cos(yaw));
                type.emissionAmount *= densityMultiplier;

                float life = (fallHeight + 0.3f) / Mathf.Abs(mean);
                var main = ps.main;
                main.startLifetime = life;
                main.maxParticles = Mathf.Max(main.maxParticles, Mathf.CeilToInt(type.emissionAmount * life * 1.3f) + 100);

                main.startSizeMultiplier *= dropScale;
                var rend = ps.GetComponent<ParticleSystemRenderer>();
                if (rend != null)
                {
                    rend.velocityScale *= dropScale;
                    var mat = rend.material; // copia per questa istanza: i materiali del pacchetto non cambiano
                    var c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                    c.a = Mathf.Max(c.a, dropOpacity);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                    if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
                }
            }

            foreach (var ips in cp.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!ips.name.StartsWith("Rain Impact")) continue;
                var im = ips.main;
                im.startSizeMultiplier *= splashScale;
            }

            // Dissolvenza vicino alla camera e "soft particles": pensate per mondi grandi, qui farebbero sparire tutto
            foreach (var r in cp.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                if (r.name == "Mist") continue;
                var m = r.material;
                m.DisableKeyword("_FADING_ON");
                m.DisableKeyword("_SOFTPARTICLES_ON");
            }
        }
    }
}
