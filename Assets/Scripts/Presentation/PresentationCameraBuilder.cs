#if UNITY_EDITOR && CINEMACHINE_PRESENT
using UnityEngine;
using UnityEditor;
using Unity.Cinemachine;
using UnityEngine.Rendering.Universal;

namespace Kabanchik.Presentation
{
    /// <summary>
    /// Будує Cinemachine камеру-обліт навколо головного об'єкта (комори)
    /// для відеопрезентації сцени (п.8 ТЗ).
    /// Tools → Kabanchik → Setup Presentation Camera
    /// </summary>
    public static class PresentationCameraBuilder
    {
        [MenuItem("Tools/Kabanchik/Setup Presentation Camera")]
        public static void Setup()
        {
            var barn = GameObject.Find("Barn_HeroProp");
            Vector3 center = barn != null ? barn.transform.position + Vector3.up * 2f : new Vector3(0f, 2f, 0f);
            Transform lookTarget = barn != null ? barn.transform : null;

            // Видалити старий риг, якщо є
            var old = GameObject.Find("PresentationRig");
            if (old != null) Object.DestroyImmediate(old);

            var rig = new GameObject("PresentationRig");

            // Камера з CinemachineBrain (рендериться поверх камери гравця)
            var camGo = new GameObject("PresentationCamera");
            camGo.transform.SetParent(rig.transform);
            var cam = camGo.AddComponent<Camera>();
            cam.depth = 10f;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<CinemachineBrain>();

            // CinemachineCamera — обліт навколо комори
            var cmGo = new GameObject("CM_Flyaround");
            cmGo.transform.SetParent(rig.transform);
            cmGo.transform.position = center + new Vector3(18f, 7f, 0f);

            var cm = cmGo.AddComponent<CinemachineCamera>();
            cm.Priority = 20;
            if (lookTarget != null) cm.LookAt = lookTarget;

            // Прицілювання на ціль засобами Cinemachine
            cmGo.AddComponent<CinemachineRotationComposer>();

            // Рух по колу
            var orbit = cmGo.AddComponent<PresentationOrbit>();
            orbit.center = center;
            orbit.radius = 18f;
            orbit.height = 7f;
            orbit.degreesPerSecond = 12f;

            Selection.activeGameObject = cmGo;
            Debug.Log("[Presentation] Cinemachine камеру-обліт створено.");
            EditorUtility.DisplayDialog("Камера презентації",
                "Створено Cinemachine камеру-обліт навколо комори.\n\n" +
                "Як записати відео:\n" +
                "1. (Опційно) вимкни об'єкт Player для чистого кадру\n" +
                "2. Window → General → Recorder → Open Recorder Window\n" +
                "3. Add Recorder → Movie → Start Recording, потім Play",
                "OK");
        }
    }
}
#endif
