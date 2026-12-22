# REALM BREAKER — AR Eylem Oyunu

Gerçek fiziksel ortamda çalışan AR aksiyon oyunu (AR Foundation 6.7.1, Unity 6000.3.12f1, URP 17.3.0).

## Hızlı Başlangıç
1. Unity'de projeyi açın. `Assets/Scripts/Editor/RBSetupTool.cs` otomatik kurulumu bir kez çalıştırır
   (veya menüden **RealmBreaker > Projeyi Kur**).
2. AR sahnesi: `Assets/Scenes/RealmBreaker_AR.unity` (Build Settings'te ilk sırada).
3. Masaüstü testi: Editörde **XR Simulation** loader'ı + bir simülasyon ortamı seçin (bkz. src notlar).
4. Android cihaz testi: Build Settings > Android, XR Plug-in Management'ta ARCore açık olmalı.

## Dosya Haritası
```
Assets/Scripts/
  Core/        GameManager (fazlar/dalgalar), GameEvents (olay veri yolu), ScoreManager,
               GameInput (dokunma soyutlaması), BootstrapFallback
  AR/          ARPlacementManager (zemin tarama + raycast yerleştirme + anchor), PortalController
  Gameplay/    MonsterController/Factory (3 tip), BossController, CrystalController/Factory,
               GauntletController (3 yetenek), EnergyProjectile
  Presentation/ MaterialBank, ProceduralMeshes (konik/torüs), AudioBank (prosedürel ses), SceneBootstrapper
  UI/          UIManager (menü, HUD, sonuç — tamamen kodla kurulur)
  Logic/       Saf mantık (UnityEngine'siz, birim testli): ScoreLedger, CooldownTracker, WaveSchedule
  Editor/      RBSetupTool (kurulum: XR loader'ları, URP AR feature'ları, materyaller, düzlem prefab'ı, sahneler)
```

## Oynanış
- Zemin taranır → ekrana dokunun → mor portal açılır.
- Aşama 1: küçük yaratıklar. Aşama 2: büyükler + kristaller. Aşama 3: Boss.
- Yetenekler (1/2/3 veya butonlar): Mor Enerji (25, 0.35sn), Mavi Dondurma (3.5sn dondurur), Kırmızı Alan Patlaması (55, 1.4m yarıçap, 6sn).
- Puanlar: Küçük +10, Büyük +20, Kristal +5, Boss +50.
```

