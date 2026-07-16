#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// 테스트용 임시 툴 - PlayerPrefs에 저장된 진행 상황(날짜, 게이지)을 초기화해서
// 다음 Play부터 항상 1일차부터 테스트할 수 있게 해준다.
// 테스트가 끝나면 이 파일(및 Assets/Editor 폴더)은 삭제해도 무방하다.
public static class DevTools
{
    [MenuItem("Tools/저장 데이터 초기화")]
    static void ResetSaveData()
    {
        SatisfactionManager.DeleteSave();
        Debug.Log("[DevTools] 저장된 진행 상황을 초기화했습니다. 다음 Play부터 1일차로 시작합니다.");
    }
}
#endif
