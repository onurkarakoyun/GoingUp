using System.Collections.Generic;
using UnityEngine;

namespace Elevator.Skills
{
    /// <summary>Skills that can be offered as reward cards.</summary>
    [CreateAssetMenu(menuName = "Elevator/Skills/Skill Pool", fileName = "SkillPool")]
    public sealed class SkillPoolSO : ScriptableObject
    {
        public List<SkillData> Skills = new List<SkillData>();

        /// <summary>
        /// Up to <paramref name="count"/> distinct random skills, skipping excluded ones when possible.
        /// Skills whose MinFloor is above <paramref name="floor"/> are never offered.
        /// </summary>
        public List<SkillData> Draw(int count, ICollection<SkillData> exclude, int floor = int.MaxValue)
        {
            var preferred = new List<SkillData>();
            var fallback = new List<SkillData>();
            foreach (SkillData s in Skills)
            {
                if (s == null || s.MinFloor > floor) continue;
                if (exclude != null && exclude.Contains(s)) fallback.Add(s);
                else preferred.Add(s);
            }
            Shuffle(preferred);
            Shuffle(fallback);

            var result = new List<SkillData>(count);
            foreach (SkillData s in preferred) { if (result.Count < count) result.Add(s); }
            foreach (SkillData s in fallback) { if (result.Count < count) result.Add(s); }
            return result;
        }

        private static void Shuffle(List<SkillData> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
