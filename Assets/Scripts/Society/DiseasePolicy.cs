namespace CivilizationSim.Society
{
    /// <summary>병이 돌 때 부족이 숙고로 정하는 대응 (필수 25, GameConcept.md 7.6).</summary>
    public enum DiseasePolicy
    {
        None,
        Isolate, // 격리 — 옮는 것이 줄어든다
        Ritual,  // 의식 — 죽는 사람이 줄어든다(지도자·해석자의 권위를 씀)
        Endure,  // 견딘다 — 아무것도 하지 않는다
    }
}
