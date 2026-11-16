using UnityEngine;

namespace CivilizationSim.UI
{
    /// <summary>
    /// 씬의 UIStyleConfig를 UITheme에 연결한다. 다른 UI가 Awake에서 패널을 만들기 전에 실행되도록 실행 순서를 앞당긴다.
    /// 루트 Canvas에 붙인다(2026-11-02 "메인 화면 가독성 개선" 5단계).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class UIStyleProvider : MonoBehaviour
    {
        [SerializeField] private UIStyleConfig config;

        private void Awake()
        {
            if (config != null)
            {
                UITheme.SetStyle(config);
            }
        }
    }
}
