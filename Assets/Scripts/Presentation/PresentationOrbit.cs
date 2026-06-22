using UnityEngine;

namespace Kabanchik.Presentation
{
    /// <summary>
    /// Орбітальний рух камери навколо центру сцени для відеопрезентації.
    /// Позицію рухає цей скрипт, а прицілювання робить CinemachineRotationComposer.
    /// </summary>
    public class PresentationOrbit : MonoBehaviour
    {
        public Vector3 center = Vector3.zero;
        public float radius = 18f;
        public float height = 7f;
        public float degreesPerSecond = 12f;
        public float startAngle = 0f;

        private float angle;

        void OnEnable() => angle = startAngle;

        void Update()
        {
            angle += degreesPerSecond * Time.deltaTime;
            float r = angle * Mathf.Deg2Rad;
            transform.position = center + new Vector3(Mathf.Cos(r) * radius, height, Mathf.Sin(r) * radius);
        }
    }
}
