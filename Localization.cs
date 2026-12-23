using System.Globalization;
using System.IO;
using System.Text.Json;

namespace DefenderQuarantineManager;

public static class Loc
{
    private static readonly string SettingsDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DefenderQuarantineManager");
    private static readonly string SettingsPath = Path.Combine(SettingsDir, "settings.json");

    public static string CurrentLanguage { get; private set; } = "en";
    public static event Action? LanguageChanged;

    private static readonly Dictionary<string, string> En = new()
    {
        ["AppTitle"] = "Defender Quarantine Manager",
        ["HeaderTitle"] = "Windows Defender Quarantine Manager",
        ["HeaderSubtitle"] = "Bulk restore, move, delete, sort, timed pause, and exclusion cleanup",
        ["BadgeAdmin"] = "Administrator",
        ["BadgeStandard"] = "Standard User",
        ["BtnRefresh"] = "↻ Refresh (F5)",
        ["LangToggleTip"] = "Switch interface language (English / Türkçe)",

        // Real-Time Protection Timed Pause bar
        ["RtpLabel"] = "Real-Time Protection:",
        ["RtpOn"] = "Active",
        ["RtpOff"] = "Paused",
        ["RtpPausedCountdown"] = "Paused ({0} left)",
        ["RtpUnknown"] = "Unknown",
        ["TpBadgeOn"] = "Tamper Protection: ON",
        ["TpBadgeOff"] = "Tamper Protection: OFF",
        ["TpBadgeTip"] = "Windows blocks programmatic toggling of Real-Time Protection while Tamper Protection is ON.",
        ["BtnPause5"] = "⏸ 5 min",
        ["BtnPause10"] = "⏸ 10 min",
        ["BtnPause30"] = "⏸ 30 min",
        ["BtnResumeNow"] = "▶ Resume Now",
        ["BtnWinSec"] = "⚙ Windows Security",
        ["BtnWinSecTip"] = "Open Windows Security → Virus & threat protection settings",
        ["MsgTamperBlocked"] = "Tamper Protection is currently ON in Windows Security.\n\nWindows blocks apps and PowerShell from toggling Real-Time Protection while Tamper Protection is enabled. To use timed pause, turn off 'Tamper Protection' in Windows Security → Virus & threat protection settings.\n\nOpen Windows Security settings now?",
        ["TitleTamperBlocked"] = "Tamper Protection Active",
        ["LogRtpPaused"] = "Real-Time Protection paused for {0} minute(s) (auto-resume at {1}).",
        ["LogRtpPauseFailed"] = "Could not pause Real-Time Protection: {0}",
        ["LogRtpResumed"] = "Real-Time Protection re-enabled.",
        ["LogRtpAutoResumed"] = "Timer expired — Real-Time Protection automatically re-enabled.",
        ["LogRtpResumeFailed"] = "Failed to re-enable Real-Time Protection: {0}",
        ["StatusPausingRtp"] = "Pausing Real-Time Protection for {0} min...",
        ["StatusResumingRtp"] = "Re-enabling Real-Time Protection...",
        ["MsgCloseWhilePaused"] = "Windows Defender Real-Time Protection is currently paused ({0} remaining).\n\nRe-enable Real-Time Protection now before closing?",
        ["TitleCloseWhilePaused"] = "Real-Time Protection Paused",
        ["SvcRtpStillActive"] = "Windows kept Real-Time Protection active (Tamper Protection or Group Policy may be blocking changes).",
        ["SvcRtpSetFail"] = "Set-MpPreference failed (exit code {0}).",

        ["TabQuarantine"] = "Quarantined Items ({0})",
        ["TabExclusions"] = "Defender Exclusions ({0})",
        ["TabExclusionsMissing"] = "Defender Exclusions ({0} • {1} Missing)",
        ["HeaderStats"] = "Quarantine: {0} (Selected: {1}) | Exclusions: {2} (Missing: {3})",

        ["SearchPlaceholder"] = "Search: file name, threat, or folder path...",
        ["SearchTip"] = "Filter by file name, threat name, or folder path",
        ["FolderFilterTip"] = "Quick filter by parent directory",
        ["AllFolders"] = "All Folders ({0})",
        ["SortTip"] = "Sort order",
        ["SortQDateDesc"] = "Sort: Date (Newest → Oldest)",
        ["SortQDateAsc"] = "Sort: Date (Oldest → Newest)",
        ["SortQNameAsc"] = "Sort: File Name (A → Z)",
        ["SortQNameDesc"] = "Sort: File Name (Z → A)",
        ["SortQThreatAsc"] = "Sort: Threat Name (A → Z)",
        ["SortQDirAsc"] = "Sort: Folder (A → Z)",
        ["SortQExclAsc"] = "Sort: Not Excluded First",
        ["SortQSelDesc"] = "Sort: Selected First",

        ["BtnSelectVisible"] = "Select Visible",
        ["BtnClear"] = "Clear",
        ["BtnInvert"] = "Invert",

        ["ColSelect"] = "Sel",
        ["ColFileName"] = "File Name",
        ["ColThreatName"] = "Threat Name",
        ["ColOrigFolder"] = "Original Folder",
        ["ColQuarantineDate"] = "Quarantined At",
        ["ColExclusion"] = "Excluded",
        ["BadgeExcluded"] = "Excluded",
        ["BadgeNo"] = "No",

        ["CtxOpenFolder"] = "Open Folder in Explorer",
        ["CtxCopyPath"] = "Copy Full File Path",
        ["CtxExcludeSingleDir"] = "Add This Folder to Exclusions",

        ["ChkAutoExclude"] = "Automatically add target folder(s) to exclusions before restore/move (recommended)",
        ["ChkPurgeOnMove"] = "Also remove quarantine record when moving to another folder",
        ["BtnRestore"] = "✔ Restore (Original Location)",
        ["BtnRestoreMove"] = "📂 Restore & Move to Folder...",
        ["BtnAddExclusion"] = "🛡 Add Folder to Exclusions...",
        ["BtnDelete"] = "🗑 Delete Selected Permanently",

        ["ExclSearchPlaceholder"] = "Search exclusion paths...",
        ["ExclSearchTip"] = "Filter exclusion paths",
        ["ExclStatusTip"] = "Filter by path status",
        ["ExclFilterAll"] = "Status: All",
        ["ExclFilterMissing"] = "Missing Only",
        ["ExclFilterExists"] = "Existing Only",
        ["ExclFilterOther"] = "Offline Drive / Pattern",
        ["ExclSortTip"] = "Exclusion sort order",
        ["SortEStatusAsc"] = "Sort: Missing First",
        ["SortEPathAsc"] = "Sort: Path (A → Z)",
        ["SortEPathDesc"] = "Sort: Path (Z → A)",
        ["SortETypeAsc"] = "Sort: Type (A → Z)",
        ["SortESelDesc"] = "Sort: Selected First",
        ["BtnExclSelectMissing"] = "Select Missing",

        ["ColStatus"] = "Status",
        ["ColType"] = "Type",
        ["ColExclPath"] = "Excluded Directory / File Path",
        ["StatusExists"] = "Exists",
        ["StatusMissing"] = "Missing",
        ["StatusDriveUnavailable"] = "Drive Offline",
        ["StatusWildcard"] = "Pattern (*)",
        ["StatusUnknown"] = "Unknown",
        ["TypeFolder"] = "Folder",
        ["TypeFile"] = "File",
        ["TypeMissing"] = "Missing",
        ["TypePattern"] = "Pattern",
        ["TypeNetwork"] = "Network",
        ["TypeOffline"] = "Offline",
        ["TypeRule"] = "Rule",
        ["TypeUnknown"] = "Unknown",

        ["CtxExclCopyPath"] = "Copy Path",
        ["CtxExclRemoveSingle"] = "Remove This Exclusion",

        ["BtnExclAddFolder"] = "+ Add Folder",
        ["BtnExclAddFile"] = "+ Add File",
        ["BtnExclCleanMissing"] = "🧹 Clean Missing ({0})",
        ["BtnExclCleanMissingTip"] = "Removes exclusions for files/folders that no longer exist on mounted drives (preserves offline/locked drives and wildcard patterns)",
        ["BtnExclRemove"] = "🗑 Remove Selected",
        ["ExclSummary"] = "Exists: {0} | Missing: {1} | Drive Offline: {2} | Selected: {3}",

        ["LogTitle"] = "Operation Log",
        ["StatusReady"] = "Ready.",
        ["StatusReadyStats"] = "Ready. ({0} quarantined, {1} exclusions, {2} missing exclusions)",
        ["StatusLoading"] = "Reading Windows Defender quarantine and exclusion lists...",
        ["StatusError"] = "An error occurred.",
        ["StatusCopied"] = "Copied to clipboard: {0}",
        ["LogRefreshed"] = "List updated: {0} quarantined items, {1} exclusion paths ({2} missing).",
        ["LogLoadError"] = "ERROR: Failed to read Defender data: {0}",
        ["MsgLoadError"] = "An error occurred while reading Windows Defender data:\n{0}",
        ["TitleError"] = "Error",
        ["TitleWarning"] = "Warning",
        ["TitleNoSelection"] = "No Selection",
        ["TitleClean"] = "Clean",

        ["MsgSelectToRestore"] = "Please select at least one quarantined item to restore.",
        ["MsgConfirmRestore"] = "The selected {0} item(s) will be restored to their original locations.",
        ["MsgConfirmRestoreExcl"] = "\n\nBefore restoring, {0} folder(s) will be added to Defender exclusions.",
        ["MsgContinue"] = "\n\nDo you want to continue?",
        ["TitleRestore"] = "Restore from Quarantine",
        ["StatusRestoring"] = "Restoring from quarantine...",
        ["StatusAddingExcl"] = "Adding folders to exclusions...",
        ["StatusRestoringItem"] = "Restoring ({0}/{1}): {2}",
        ["StatusDoneCounts"] = "Completed: {0} succeeded, {1} failed.",

        ["MsgSelectToMove"] = "Please select at least one item to restore and move.",
        ["DlgMoveDesc"] = "Select destination folder for the {0} selected file(s)",
        ["StatusMovingTo"] = "Moving files to '{0}'...",
        ["StatusAddingTargetExcl"] = "Adding destination folder to exclusions: {0}",
        ["LogTargetExcl"] = "Destination exclusion: {0} ({1})",
        ["StatusMovingItem"] = "Moving ({0}/{1}): {2}",
        ["MsgMoveDoneOpen"] = "Move completed: {0} succeeded, {1} failed.\n\nOpen destination folder in Explorer?\n{2}",
        ["TitleMoveDone"] = "Move Completed",
        ["StatusMoveDone"] = "Move completed: {0} succeeded, {1} failed.",

        ["StatusAddingExclPlural"] = "Adding Defender exclusions...",
        ["StatusExclAddDone"] = "Exclusion update completed.",
        ["StatusRemovingExcl"] = "Removing {0} exclusion path(s)...",
        ["StatusExclRemoveDone"] = "Exclusion removal completed.",
        ["LogDetail"] = "Details: {0}",
        ["LogFolderNotFound"] = "Folder not found on disk: {0}",
        ["LogPathNotFound"] = "Path does not exist on disk: {0}",

        ["MsgSelectToDelete"] = "Please select at least one item to delete.",
        ["MsgDeleteDiskWarn"] = "\n\nWARNING: {0} of the selected item(s) currently exist on disk at their original path and will also be deleted!",
        ["MsgConfirmDelete"] = "The selected {0} item(s) will be PERMANENTLY deleted from quarantine and disk.{1}\n\nThis action cannot be undone. Continue?",
        ["TitleConfirmDelete"] = "Confirm Permanent Deletion",
        ["StatusDeleting"] = "Deleting selected files...",
        ["StatusDeletingItem"] = "Deleting ({0}/{1}): {2}",
        ["StatusDeleteDone"] = "Deletion completed: {0} succeeded, {1} failed.",

        ["MsgNoMissingExcl"] = "No missing exclusion paths were found on mounted drives.",
        ["MsgMorePaths"] = "  ... and {0} more path(s)",
        ["MsgConfirmCleanMissing"] = "{0} Defender exclusion(s) that no longer exist on disk will be removed:\n\n{1}\n\n(Note: Paths on offline/locked drives and wildcard patterns are preserved.)\n\nDo you want to continue?",
        ["TitleCleanMissing"] = "Clean Missing Exclusions",
        ["DlgAddExclFolder"] = "Select a folder to add to Defender exclusions",
        ["DlgAddExclFile"] = "Select file(s) to add to Defender exclusions",
        ["MsgSelectExclToRemove"] = "Please select at least one exclusion path to remove.",
        ["MsgConfirmRemoveExcl"] = "The selected {0} exclusion path(s) will be removed from Defender. Continue?",
        ["TitleRemoveExcl"] = "Remove Exclusions",

        // ExcludeDialog
        ["ExclDlgTitle"] = "Folders to Add to Defender Exclusions",
        ["ExclDlgHint"] = "Edit the exclusion list below (one folder or file path per line):",
        ["ExclDlgUpOne"] = "↑ Move All Up One Level",
        ["ExclDlgPickFolder"] = "+ Pick Folder & Add",
        ["ExclDlgReset"] = "Reset",
        ["ExclDlgCount"] = "Total {0} unique path(s) will be added.",
        ["ExclDlgConfirm"] = "Add to Exclusions",
        ["ExclDlgCancel"] = "Cancel",
        ["ExclDlgEmptyWarn"] = "Please enter at least one valid folder or file path.",

        // Service messages
        ["SvcNoPathsToAdd"] = "No paths to add.",
        ["SvcExclAdded"] = "Added {0} exclusion path(s).",
        ["SvcExclAddFail"] = "Failed to add exclusions (exit code {0}).",
        ["SvcNoPathsToRemove"] = "No paths to remove.",
        ["SvcExclRemoved"] = "Removed {0} exclusion path(s).",
        ["SvcExclRemoveFail"] = "Failed to remove exclusions (exit code {0}).",
        ["SvcRestored"] = "Restored: {0}",
        ["SvcRestoreFail"] = "Restore failed ({0}): {1}",
        ["SvcMoveExtractFail"] = "Failed to extract for move ({0}): {1}",
        ["SvcMoved"] = "Moved: {0}{1}",
        ["SvcPurgedNote"] = " (also cleared from quarantine)",
        ["SvcPurgeFailNote"] = " (note: could not clear from quarantine: {0})",
        ["SvcSkipDiskExists"] = "Skipped (file already exists at original location): {0}",
        ["SvcDiskDeleteFail"] = "Could not delete existing disk file ({0}): {1}",
        ["SvcNoOverwrite"] = "Quarantine record kept because a file already exists at the original path.",
        ["SvcDeleted"] = "Permanently deleted: {0}",
        ["SvcDeleteFail"] = "Delete/purge failed ({0}): {1}",
        ["SvcDeleteEx"] = "Delete exception ({0}): {1}",
        ["SvcNoOutput"] = "No output"
    };

    private static readonly Dictionary<string, string> Tr = new()
    {
        ["AppTitle"] = "Defender Karantina Yöneticisi",
        ["HeaderTitle"] = "Windows Defender Karantina Yöneticisi",
        ["HeaderSubtitle"] = "Toplu geri yükleme, taşıma, silme, sıralama, süreli duraklatma ve dışlama temizliği",
        ["BadgeAdmin"] = "Yönetici",
        ["BadgeStandard"] = "Standart Kullanıcı",
        ["BtnRefresh"] = "↻ Yenile (F5)",
        ["LangToggleTip"] = "Arayüz dilini değiştir (English / Türkçe)",

        // Real-Time Protection Timed Pause bar
        ["RtpLabel"] = "Gerçek Zamanlı Koruma:",
        ["RtpOn"] = "Açık",
        ["RtpOff"] = "Kapalı",
        ["RtpPausedCountdown"] = "Duraklatıldı ({0} kaldı)",
        ["RtpUnknown"] = "Bilinmiyor",
        ["TpBadgeOn"] = "Kurcalama Koruması: AÇIK",
        ["TpBadgeOff"] = "Kurcalama Koruması: KAPALI",
        ["TpBadgeTip"] = "Kurcalamaya Karşı Koruma açıkken Windows, gerçek zamanlı korumanın komutla kapatılmasına izin vermez.",
        ["BtnPause5"] = "⏸ 5 dk",
        ["BtnPause10"] = "⏸ 10 dk",
        ["BtnPause30"] = "⏸ 30 dk",
        ["BtnResumeNow"] = "▶ Şimdi Aç",
        ["BtnWinSec"] = "⚙ Windows Güvenliği",
        ["BtnWinSecTip"] = "Windows Güvenliği → Virüs ve tehdit koruması ayarlarını aç",
        ["MsgTamperBlocked"] = "Windows Güvenliği'nde Kurcalamaya Karşı Koruma (Tamper Protection) şu anda AÇIK.\n\nBu koruma açıkken Windows, uygulamaların veya PowerShell'in gerçek zamanlı korumayı kapatmasına izin vermez. Süreli duraklatmayı kullanmak için Windows Güvenliği → Virüs ve tehdit koruması ayarları sayfasından 'Kurcalamaya Karşı Koruma'yı kapatmanız gerekir.\n\nWindows Güvenliği ayarlarını şimdi açmak ister misiniz?",
        ["TitleTamperBlocked"] = "Kurcalamaya Karşı Koruma Açık",
        ["LogRtpPaused"] = "Gerçek Zamanlı Koruma {0} dakika süreyle duraklatıldı (otomatik açılış: {1}).",
        ["LogRtpPauseFailed"] = "Gerçek Zamanlı Koruma duraklatılamadı: {0}",
        ["LogRtpResumed"] = "Gerçek Zamanlı Koruma yeniden açıldı.",
        ["LogRtpAutoResumed"] = "Süre doldu — Gerçek Zamanlı Koruma otomatik olarak yeniden açıldı.",
        ["LogRtpResumeFailed"] = "Gerçek Zamanlı Koruma yeniden açılamadı: {0}",
        ["StatusPausingRtp"] = "Gerçek Zamanlı Koruma {0} dk duraklatılıyor...",
        ["StatusResumingRtp"] = "Gerçek Zamanlı Koruma yeniden açılıyor...",
        ["MsgCloseWhilePaused"] = "Windows Defender Gerçek Zamanlı Koruma şu anda duraklatılmış durumda ({0} kaldı).\n\nUygulamayı kapatmadan önce Gerçek Zamanlı Korumayı şimdi yeniden açmak ister misiniz?",
        ["TitleCloseWhilePaused"] = "Gerçek Zamanlı Koruma Duraklatılmış",
        ["SvcRtpStillActive"] = "Windows gerçek zamanlı korumayı açık tuttu (Kurcalamaya Karşı Koruma veya Grup İlkesi engelliyor olabilir).",
        ["SvcRtpSetFail"] = "Set-MpPreference başarısız oldu (kod {0}).",

        ["TabQuarantine"] = "Karantinadaki Öğeler ({0})",
        ["TabExclusions"] = "Defender Dışlamaları ({0})",
        ["TabExclusionsMissing"] = "Defender Dışlamaları ({0} • {1} Yok)",
        ["HeaderStats"] = "Karantina: {0} (Seçili: {1}) | Dışlama: {2} (Var olmayan: {3})",

        ["SearchPlaceholder"] = "Ara: dosya adı, tehdit veya dizin...",
        ["SearchTip"] = "Dosya adı, tehdit adı veya klasör yolu ile filtrele",
        ["FolderFilterTip"] = "Klasöre göre hızlı filtrele",
        ["AllFolders"] = "Tüm Klasörler ({0})",
        ["SortTip"] = "Sıralama ölçütü",
        ["SortQDateDesc"] = "Sırala: Tarih (Yeni → Eski)",
        ["SortQDateAsc"] = "Sırala: Tarih (Eski → Yeni)",
        ["SortQNameAsc"] = "Sırala: Dosya Adı (A → Z)",
        ["SortQNameDesc"] = "Sırala: Dosya Adı (Z → A)",
        ["SortQThreatAsc"] = "Sırala: Tehdit Adı (A → Z)",
        ["SortQDirAsc"] = "Sırala: Klasör (A → Z)",
        ["SortQExclAsc"] = "Sırala: Dışlanmamış Önce",
        ["SortQSelDesc"] = "Sırala: Seçililer Önce",

        ["BtnSelectVisible"] = "Görünenleri Seç",
        ["BtnClear"] = "Temizle",
        ["BtnInvert"] = "Ters Çevir",

        ["ColSelect"] = "Seç",
        ["ColFileName"] = "Dosya Adı",
        ["ColThreatName"] = "Tehdit Adı",
        ["ColOrigFolder"] = "Orijinal Klasör",
        ["ColQuarantineDate"] = "Karantina Tarihi",
        ["ColExclusion"] = "Dışlama",
        ["BadgeExcluded"] = "Dışlanmış",
        ["BadgeNo"] = "Hayır",

        ["CtxOpenFolder"] = "Klasörü Explorer'da Aç",
        ["CtxCopyPath"] = "Tam Dosya Yolunu Kopyala",
        ["CtxExcludeSingleDir"] = "Sadece Bu Klasörü Dışlamalara Ekle",

        ["ChkAutoExclude"] = "Çıkarmadan / taşımadan önce hedef dizini otomatik dışlamalara ekle (önerilen)",
        ["ChkPurgeOnMove"] = "Başka dizine taşırken karantina kaydını da temizle",
        ["BtnRestore"] = "✔ Karantinadan Çıkar (Orijinal Yere)",
        ["BtnRestoreMove"] = "📂 Çıkar ve Başka Dizine Taşı...",
        ["BtnAddExclusion"] = "🛡 Dizini Dışlamalara Ekle...",
        ["BtnDelete"] = "🗑 Seçili Dosyaları Kalıcı Sil",

        ["ExclSearchPlaceholder"] = "Dışlamalarda ara...",
        ["ExclSearchTip"] = "Dışlama yollarında ara",
        ["ExclStatusTip"] = "Duruma göre filtrele",
        ["ExclFilterAll"] = "Durum: Tümü",
        ["ExclFilterMissing"] = "Sadece Var Olmayanlar",
        ["ExclFilterExists"] = "Sadece Mevcut Olanlar",
        ["ExclFilterOther"] = "Sürücü Kapalı / Desen",
        ["ExclSortTip"] = "Dışlama sıralaması",
        ["SortEStatusAsc"] = "Sırala: Var Olmayanlar Önce",
        ["SortEPathAsc"] = "Sırala: Yol (A → Z)",
        ["SortEPathDesc"] = "Sırala: Yol (Z → A)",
        ["SortETypeAsc"] = "Sırala: Tür (A → Z)",
        ["SortESelDesc"] = "Sırala: Seçililer Önce",
        ["BtnExclSelectMissing"] = "Var Olmayanları Seç",

        ["ColStatus"] = "Durum",
        ["ColType"] = "Tür",
        ["ColExclPath"] = "Dışlanan Dizin / Dosya Yolu",
        ["StatusExists"] = "Mevcut",
        ["StatusMissing"] = "Var Olmuyor",
        ["StatusDriveUnavailable"] = "Sürücü Kapalı",
        ["StatusWildcard"] = "Desen (*)",
        ["StatusUnknown"] = "Bilinmiyor",
        ["TypeFolder"] = "Klasör",
        ["TypeFile"] = "Dosya",
        ["TypeMissing"] = "Yok",
        ["TypePattern"] = "Desen",
        ["TypeNetwork"] = "Ağ Yolu",
        ["TypeOffline"] = "Çevrimdışı",
        ["TypeRule"] = "Kural",
        ["TypeUnknown"] = "Bilinmiyor",

        ["CtxExclCopyPath"] = "Yolu Kopyala",
        ["CtxExclRemoveSingle"] = "Bu Dışlamayı Kaldır",

        ["BtnExclAddFolder"] = "+ Klasör Ekle",
        ["BtnExclAddFile"] = "+ Dosya Ekle",
        ["BtnExclCleanMissing"] = "🧹 Var Olmayanları Temizle ({0})",
        ["BtnExclCleanMissingTip"] = "Bağlı disklerde artık mevcut olmayan dosya/klasör dışlamalarını topluca kaldırır (kilitli/bağlı olmayan sürücülere ve * desenlerine dokunmaz)",
        ["BtnExclRemove"] = "🗑 Seçilileri Kaldır",
        ["ExclSummary"] = "Mevcut: {0} | Var Olmuyor: {1} | Sürücü Kapalı: {2} | Seçili: {3}",

        ["LogTitle"] = "İşlem Günlüğü",
        ["StatusReady"] = "Hazır.",
        ["StatusReadyStats"] = "Hazır. ({0} karantina, {1} dışlama, {2} var olmayan dışlama)",
        ["StatusLoading"] = "Windows Defender karantina ve dışlama listesi okunuyor...",
        ["StatusError"] = "Hata oluştu.",
        ["StatusCopied"] = "Panoya kopyalandı: {0}",
        ["LogRefreshed"] = "Liste güncellendi: {0} karantina öğesi, {1} dışlama yolu ({2} var olmayan).",
        ["LogLoadError"] = "HATA: Liste alınamadı: {0}",
        ["MsgLoadError"] = "Defender verileri okunurken hata oluştu:\n{0}",
        ["TitleError"] = "Hata",
        ["TitleWarning"] = "Uyarı",
        ["TitleNoSelection"] = "Seçim Yok",
        ["TitleClean"] = "Temiz",

        ["MsgSelectToRestore"] = "Lütfen karantinadan çıkarılacak en az bir öğe seçin.",
        ["MsgConfirmRestore"] = "Seçili {0} öğe orijinal konumlarına geri yüklenecek.",
        ["MsgConfirmRestoreExcl"] = "\n\nÖncesinde {0} klasör Defender dışlamalarına eklenecek.",
        ["MsgContinue"] = "\n\nDevam edilsin mi?",
        ["TitleRestore"] = "Karantinadan Çıkar",
        ["StatusRestoring"] = "Karantinadan çıkarılıyor...",
        ["StatusAddingExcl"] = "Dizinler dışlamalara ekleniyor...",
        ["StatusRestoringItem"] = "Çıkarılıyor ({0}/{1}): {2}",
        ["StatusDoneCounts"] = "Tamamlandı: {0} başarılı, {1} hatalı.",

        ["MsgSelectToMove"] = "Lütfen çıkarılıp taşınacak en az bir öğe seçin.",
        ["DlgMoveDesc"] = "Seçili {0} dosyanın taşınacağı hedef klasörü seçin",
        ["StatusMovingTo"] = "Dosyalar '{0}' klasörüne taşınıyor...",
        ["StatusAddingTargetExcl"] = "Hedef dizin dışlamalara ekleniyor: {0}",
        ["LogTargetExcl"] = "Hedef dizin dışlama: {0} ({1})",
        ["StatusMovingItem"] = "Taşınıyor ({0}/{1}): {2}",
        ["MsgMoveDoneOpen"] = "Taşıma tamamlandı: {0} başarılı, {1} hatalı.\n\nHedef klasörü Explorer'da açmak ister misiniz?\n{2}",
        ["TitleMoveDone"] = "Taşıma Tamamlandı",
        ["StatusMoveDone"] = "Taşıma tamamlandı: {0} başarılı, {1} hatalı.",

        ["StatusAddingExclPlural"] = "Defender dışlamaları ekleniyor...",
        ["StatusExclAddDone"] = "Dışlama işlemi tamamlandı.",
        ["StatusRemovingExcl"] = "{0} dışlama yolu kaldırılıyor...",
        ["StatusExclRemoveDone"] = "Dışlama kaldırma tamamlandı.",
        ["LogDetail"] = "Detay: {0}",
        ["LogFolderNotFound"] = "Klasör diskte bulunamadı: {0}",
        ["LogPathNotFound"] = "Yol diskte mevcut değil: {0}",

        ["MsgSelectToDelete"] = "Lütfen silinecek en az bir öğe seçin.",
        ["MsgDeleteDiskWarn"] = "\n\nUYARI: Seçili öğelerden {0} tanesinin orijinal yolunda diskte dosya mevcut. Onlar da silinecektir!",
        ["MsgConfirmDelete"] = "Seçili {0} öğe karantinadan ve diskten KALICI olarak silinecek.{1}\n\nBu işlem geri alınamaz. Devam edilsin mi?",
        ["TitleConfirmDelete"] = "Kalıcı Silme Onayı",
        ["StatusDeleting"] = "Seçili dosyalar siliniyor...",
        ["StatusDeletingItem"] = "Siliniyor ({0}/{1}): {2}",
        ["StatusDeleteDone"] = "Silme tamamlandı: {0} başarılı, {1} hatalı.",

        ["MsgNoMissingExcl"] = "Bağlı disklerde var olmayan dışlama yolu bulunmadı.",
        ["MsgMorePaths"] = "  ... ve {0} yol daha",
        ["MsgConfirmCleanMissing"] = "Diskte artık mevcut olmayan {0} Defender dışlaması kaldırılacak:\n\n{1}\n\n(Not: Kilitli/bağlı olmayan sürücülerdeki yollar ve * desenleri bu işlemde korunur.)\n\nDevam edilsin mi?",
        ["TitleCleanMissing"] = "Var Olmayan Dışlamaları Temizle",
        ["DlgAddExclFolder"] = "Defender dışlamalarına eklenecek klasörü seçin",
        ["DlgAddExclFile"] = "Defender dışlamalarına eklenecek dosya(ları) seçin",
        ["MsgSelectExclToRemove"] = "Kaldırmak için en az bir dışlama yolu seçin.",
        ["MsgConfirmRemoveExcl"] = "Seçili {0} dışlama yolu Defender'dan kaldırılacak. Devam edilsin mi?",
        ["TitleRemoveExcl"] = "Dışlama Kaldır",

        // ExcludeDialog
        ["ExclDlgTitle"] = "Defender Dışlamalarına Eklenecek Dizinler",
        ["ExclDlgHint"] = "Her satıra bir dizin (veya dosya) yolu olacak şekilde dışlama listesini düzenleyebilirsiniz:",
        ["ExclDlgUpOne"] = "↑ Tümünü Bir Üst Klasöre Çıkar",
        ["ExclDlgPickFolder"] = "+ Klasör Seç ve Ekle",
        ["ExclDlgReset"] = "Sıfırla",
        ["ExclDlgCount"] = "Toplam {0} benzersiz yol eklenecek.",
        ["ExclDlgConfirm"] = "Dışlamalara Ekle",
        ["ExclDlgCancel"] = "İptal",
        ["ExclDlgEmptyWarn"] = "En az bir geçerli dizin veya dosya yolu girin.",

        // Service messages
        ["SvcNoPathsToAdd"] = "Eklenecek yol yok.",
        ["SvcExclAdded"] = "{0} dışlama yolu eklendi.",
        ["SvcExclAddFail"] = "Dışlama eklenemedi (kod {0}).",
        ["SvcNoPathsToRemove"] = "Kaldırılacak yol yok.",
        ["SvcExclRemoved"] = "{0} dışlama yolu kaldırıldı.",
        ["SvcExclRemoveFail"] = "Dışlama kaldırılamadı (kod {0}).",
        ["SvcRestored"] = "Geri yüklendi: {0}",
        ["SvcRestoreFail"] = "Geri yükleme hatası ({0}): {1}",
        ["SvcMoveExtractFail"] = "Taşıma için çıkarma başarısız ({0}): {1}",
        ["SvcMoved"] = "Taşındı: {0}{1}",
        ["SvcPurgedNote"] = " (karantinadan da temizlendi)",
        ["SvcPurgeFailNote"] = " (not: karantinadan silinemedi: {0})",
        ["SvcSkipDiskExists"] = "Atlandı (orijinal konumda zaten dosya var): {0}",
        ["SvcDiskDeleteFail"] = "Diskteki mevcut dosya silinemedi ({0}): {1}",
        ["SvcNoOverwrite"] = "Orijinal yolda dosya mevcut olduğundan karantina kaydı üzerine yazılmadı.",
        ["SvcDeleted"] = "Kalıcı olarak silindi: {0}",
        ["SvcDeleteFail"] = "Silme/temizleme hatası ({0}): {1}",
        ["SvcDeleteEx"] = "Silme istisnası ({0}): {1}",
        ["SvcNoOutput"] = "Çıktı yok"
    };

    public static void Initialize()
    {
        var saved = LoadSavedLanguage();
        if (saved is "en" or "tr")
        {
            CurrentLanguage = saved;
            return;
        }

        // Auto-detect OS UI language; default to English for all non-Turkish systems
        var osLang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        CurrentLanguage = osLang.Equals("tr", StringComparison.OrdinalIgnoreCase) ? "tr" : "en";
    }

    public static void SetLanguage(string lang)
    {
        var normalized = lang.Equals("tr", StringComparison.OrdinalIgnoreCase) ? "tr" : "en";
        if (CurrentLanguage == normalized)
            return;

        CurrentLanguage = normalized;
        SaveLanguage(normalized);
        LanguageChanged?.Invoke();
    }

    public static void ToggleLanguage() => SetLanguage(CurrentLanguage == "tr" ? "en" : "tr");

    public static string T(string key)
    {
        var dict = CurrentLanguage == "tr" ? Tr : En;
        if (dict.TryGetValue(key, out var val))
            return val;
        if (En.TryGetValue(key, out var fallback))
            return fallback;
        return key;
    }

    public static string F(string key, params object[] args) => string.Format(T(key), args);

    private static string? LoadSavedLanguage()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return null;
            var json = File.ReadAllText(SettingsPath);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("language", out var prop))
                return prop.GetString()?.ToLowerInvariant();
        }
        catch { }
        return null;
    }

    private static void SaveLanguage(string lang)
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            var json = JsonSerializer.Serialize(new { language = lang });
            File.WriteAllText(SettingsPath, json);
        }
        catch { }
    }
}
