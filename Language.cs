using System;
using System.IO;
using System.Globalization;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class Converter {
 static readonly string[] Names="Deutsch|English|Español|Français|Italiano|Português|Nederlands|Polski|Türkçe|Русский|简体中文|日本語".Split('|');
 static readonly string[] Codes="de en es fr it pt nl pl tr ru zh ja".Split(' ');
 static readonly Dictionary<string,string[]> Words=@"Medieninfos|Media tags|Metadatos|Métadonnées|Metadati|Metadados|Mediagegevens|Metadane|Medya bilgisi|Метаданные|媒体信息|メディア情報
Alle Dateien|All files|Todos los archivos|Tous les fichiers|Tutti i file|Todos os arquivos|Alle bestanden|Wszystkie pliki|Tüm dosyalar|Все файлы|所有文件|全ファイル
Titel|Title|Título|Titre|Titolo|Título|Titel|Tytuł|Başlık|Название|标题|タイトル
Beschreibung|Description|Descripción|Description|Descrizione|Descrição|Beschrijving|Opis|Açıklama|Описание|描述|説明
Ersteller|Creator|Autor|Auteur|Autore|Autor|Maker|Autor|Oluşturan|Автор|作者|作者
Datum|Date|Fecha|Date|Data|Data|Datum|Data|Tarih|Дата|日期|日付
Genre|Genre|Género|Genre|Genere|Gênero|Genre|Gatunek|Tür|Жанр|类型|ジャンル
Album|Album|Álbum|Album|Album|Álbum|Album|Album|Albüm|Альбом|专辑|アルバム
Leer lassen zum Beibehalten|Leave blank to inherit|Vacío para mantener|Laisser vide pour conserver|Lascia vuoto per mantenere|Deixe vazio para manter|Leeg laten om te behouden|Puste zachowuje wartość|Korumak için boş bırakın|Оставьте пустым для сохранения|留空保留原值|空欄で継承
FFmpeg installieren …|Installing FFmpeg …|Instalando FFmpeg …|Installation de FFmpeg …|Installazione FFmpeg …|Instalando FFmpeg …|FFmpeg installeren …|Instalacja FFmpeg …|FFmpeg kuruluyor …|Установка FFmpeg …|正在安装 FFmpeg…|FFmpeg をインストール中…
Größe schätzen|Estimate size|Estimar tamaño|Estimer la taille|Stima dimensioni|Estimar tamanho|Grootte schatten|Oszacuj rozmiar|Boyutu tahmin et|Оценить размер|估算大小|サイズを推定
Geschätzt|Estimated|Estimado|Estimation|Stima|Estimativa|Geschat|Szacunkowo|Tahmini|Оценка|预计|推定
Auflösung|Resolution|Resolución|Résolution|Risoluzione|Resolução|Resolutie|Rozdzielczość|Çözünürlük|Разрешение|分辨率|解像度
Kompression|Compression|Compresión|Compression|Compressione|Compressão|Compressie|Kompresja|Sıkıştırma|Сжатие|压缩|圧縮
Hohe Qualität|High quality|Alta calidad|Haute qualité|Alta qualità|Alta qualidade|Hoge kwaliteit|Wysoka jakość|Yüksek kalite|Высокое качество|高质量|高画質
Ausgewogen|Balanced|Equilibrado|Équilibré|Bilanciato|Equilibrado|Gebalanceerd|Zrównoważona|Dengeli|Баланс|均衡|バランス
Stark komprimiert|High compression|Alta compresión|Forte compression|Alta compressione|Alta compressão|Sterke compressie|Silna kompresja|Yüksek sıkıştırma|Сильное сжатие|高压缩|高圧縮
Einstellungen|Settings|Ajustes|Paramètres|Impostazioni|Configurações|Instellingen|Ustawienia|Ayarlar|Настройки|设置|設定
Sprache|Language|Idioma|Langue|Lingua|Idioma|Taal|Język|Dil|Язык|语言|言語
Übernehmen|Apply|Aplicar|Appliquer|Applica|Aplicar|Toepassen|Zastosuj|Uygula|Применить|应用|適用
Quelle|Source|Origen|Source|Origine|Origem|Bron|Źródło|Kaynak|Источник|来源|入力
Zielordner|Output folder|Destino|Destination|Destinazione|Destino|Doelmap|Folder docelowy|Hedef klasör|Папка вывода|输出文件夹|出力フォルダー
Videos oder Ordner hier ablegen|Drop videos or a folder here|Suelta vídeos o una carpeta aquí|Déposez des vidéos ou un dossier ici|Trascina qui video o una cartella|Solte vídeos ou uma pasta aqui|Sleep video's of een map hierheen|Upuść tu filmy lub folder|Videoları veya klasörü buraya bırakın|Перетащите видео или папку сюда|将视频或文件夹拖到这里|動画またはフォルダーをドロップ
oder klicken, um einen Ordner auszuwählen|or click to choose a folder|o haz clic para elegir una carpeta|ou cliquez pour choisir un dossier|o fai clic per scegliere una cartella|ou clique para escolher uma pasta|of klik om een map te kiezen|lub kliknij, aby wybrać folder|veya klasör seçmek için tıklayın|или нажмите для выбора папки|或单击选择文件夹|またはクリックしてフォルダーを選択
Zielordner hier ablegen|Drop output folder here|Suelta la carpeta de destino|Déposez le dossier de destination|Trascina qui la cartella di destinazione|Solte a pasta de destino aqui|Sleep de doelmap hierheen|Upuść tu folder docelowy|Hedef klasörü buraya bırakın|Перетащите папку вывода|拖放输出文件夹|出力先をドロップ
Jetzt loslassen|Drop now|Suelta ahora|Relâchez ici|Rilascia qui|Solte agora|Nu loslaten|Upuść teraz|Şimdi bırakın|Отпустите здесь|松开鼠标|ここにドロップ
Automatisch im Unterordner|Automatic subfolder|Subcarpeta automática|Sous-dossier automatique|Sottocartella automatica|Subpasta automática|Automatische submap|Automatyczny podfolder|Otomatik alt klasör|Автоподпапка|自动子文件夹|自動サブフォルダー
Eigenes Zielverzeichnis|Custom folder|Carpeta personalizada|Dossier personnalisé|Cartella personalizzata|Pasta personalizada|Eigen map|Wybrany folder|Özel klasör|Выбранная папка|自定义目录|指定フォルダー
Ausgabeformat|Output format|Formato de salida|Format de sortie|Formato di uscita|Formato de saída|Uitvoerformaat|Format wyjściowy|Çıkış biçimi|Формат вывода|输出格式|出力形式
Originalauflösung|Original resolution|Resolución original|Résolution originale|Risoluzione originale|Resolução original|Originele resolutie|Oryginalna rozdzielczość|Özgün çözünürlük|Исходное разрешение|原始分辨率|元の解像度
Erste Tonspur|First audio track|Primera pista de audio|Première piste audio|Prima traccia audio|Primeira faixa de áudio|Eerste audiotrack|Pierwsza ścieżka audio|İlk ses parçası|Первая аудиодорожка|第一音轨|最初の音声トラック
Konvertieren|Convert|Convertir|Convertir|Converti|Converter|Converteren|Konwertuj|Dönüştür|Преобразовать|开始转换|変換開始
Abbrechen|Cancel|Cancelar|Annuler|Annulla|Cancelar|Annuleren|Anuluj|İptal|Отмена|取消|キャンセル
Ziel öffnen|Open folder|Abrir carpeta|Ouvrir dossier|Apri cartella|Abrir pasta|Map openen|Otwórz folder|Klasörü aç|Открыть папку|打开文件夹|出力先を開く
Fortschritt|Progress|Progreso|Progression|Avanzamento|Progresso|Voortgang|Postęp|İlerleme|Прогресс|转换进度|進捗
Verlauf|Activity|Historial|Historique|Cronologia|Histórico|Logboek|Historia|Geçmiş|Журнал|记录|履歴
Gesamt|Overall|Total|Total|Totale|Total|Totaal|Łącznie|Toplam|Всего|总计|全体
Bereit|Ready|Listo|Prêt|Pronto|Pronto|Gereed|Gotowe|Hazır|Готово|就绪|準備完了
Updates|Updates|Actualizar|Mises à jour|Aggiorna|Atualizar|Updates|Aktualizacje|Güncelle|Обновления|检查更新|更新
Design wechseln|Switch theme|Cambiar tema|Changer de thème|Cambia tema|Alterar tema|Thema wijzigen|Zmień motyw|Temayı değiştir|Сменить тему|切换主题|テーマ切替
Videos ausgewählt|videos selected|vídeos seleccionados|vidéos sélectionnées|video selezionati|vídeos selecionados|video's geselecteerd|wybranych filmów|video seçildi|видео выбрано|个视频已选|件の動画を選択
Keine Videodateien gefunden|No videos found|No se encontraron vídeos|Aucune vidéo trouvée|Nessun video trovato|Nenhum vídeo encontrado|Geen video's gevonden|Brak filmów|Video bulunamadı|Видео не найдены|未找到视频|動画が見つかりません
Prüfe Dateien|Checking files|Verificando archivos|Analyse des fichiers|Verifica file|Verificando arquivos|Bestanden controleren|Sprawdzanie plików|Dosyalar inceleniyor|Проверка файлов|正在检查文件|ファイルを確認中
Fehler|Error|Error|Erreur|Errore|Erro|Fout|Błąd|Hata|Ошибка|错误|エラー
Fertig|Done|Listo|Terminé|Completato|Concluído|Klaar|Gotowe|Tamamlandı|Готово|完成|完了
Übersprungen|Skipped|Omitidos|Ignorés|Ignorati|Ignorados|Overgeslagen|Pominięte|Atlandı|Пропущено|已跳过|スキップ
Abgebrochen|Cancelled|Cancelado|Annulé|Annullato|Cancelado|Geannuleerd|Anulowano|İptal edildi|Отменено|已取消|キャンセル済み
Datei|File|Archivo|Fichier|File|Arquivo|Bestand|Plik|Dosya|Файл|文件|ファイル
Restzeit wird berechnet …|Estimating time …|Calculando tiempo …|Estimation en cours …|Calcolo del tempo …|Calculando tempo …|Tijd berekenen …|Obliczanie czasu …|Süre hesaplanıyor …|Расчёт времени …|正在估算时间…|残り時間を計算中…
Noch ca.|Time left|Quedan aprox.|Temps restant|Tempo residuo|Tempo restante|Resterend|Pozostało|Kalan süre|Осталось|预计剩余|残り約
Dauer|Duration|Duración|Durée|Durata|Duração|Duur|Czas|Süre|Время|耗时|所要時間
Bitte Videos oder einen Quellordner auswählen.|Choose videos or a folder.|Elige vídeos o una carpeta.|Choisissez des vidéos ou un dossier.|Seleziona video o una cartella.|Escolha vídeos ou uma pasta.|Kies video's of een map.|Wybierz filmy lub folder.|Video veya klasör seçin.|Выберите видео или папку.|请选择视频或文件夹。|動画かフォルダーを選択してください。
Bitte einen anderen Zielordner wählen.|Choose a different output folder.|Elige otra carpeta de destino.|Choisissez un autre dossier.|Scegli una cartella diversa.|Escolha outra pasta de destino.|Kies een andere doelmap.|Wybierz inny folder docelowy.|Farklı hedef klasör seçin.|Выберите другую папку.|请选择其他输出文件夹。|別の出力先を選択してください。
Prüfe …|Checking …|Buscando …|Recherche …|Verifica …|Verificando …|Zoeken …|Sprawdzam …|Kontrol …|Проверка …|检查中…|確認中…
ist aktuell.|is up to date.|está actualizado.|est à jour.|è aggiornato.|está atualizado.|is actueel.|jest aktualny.|güncel.|обновлена.|已是最新版本。|は最新です。
Update installieren und neu starten?|Install update and restart?|¿Instalar y reiniciar?|Installer et redémarrer ?|Installare e riavviare?|Instalar e reiniciar?|Installeren en herstarten?|Zainstalować i uruchomić ponownie?|Yüklensin ve yeniden başlatılsın mı?|Установить и перезапустить?|安装并重启？|更新して再起動しますか？
Update nicht installiert.|Update not installed.|Actualización no instalada.|Mise à jour non installée.|Aggiornamento non installato.|Atualização não instalada.|Update niet geïnstalleerd.|Nie zainstalowano aktualizacji.|Güncelleme yüklenmedi.|Обновление не установлено.|未安装更新。|更新できませんでした。
Start|Start|Inicio|Début|Avvio|Início|Start|Start|Başlat|Старт|开始|開始
Abschluss läuft …|Finishing …|Finalizando …|Finalisation …|Completamento …|Finalizando …|Afronden …|Kończenie …|Tamamlanıyor …|Завершение …|正在完成…|処理中…
Länge unbekannt|Unknown duration|Duración desconocida|Durée inconnue|Durata sconosciuta|Duração desconhecida|Duur onbekend|Nieznany czas|Süre bilinmiyor|Длительность неизвестна|时长未知|長さ不明
Abbruch läuft …|Cancelling …|Cancelando …|Annulation …|Annullamento …|Cancelando …|Annuleren …|Anulowanie …|İptal ediliyor …|Отмена …|正在取消…|中止中…".Replace("\r","").Split('\n').Select(r=>r.Split('|')).ToDictionary(r=>r[0]);
 static int language;
 static string L(string key){return Words[key][language];}
 string LanguagePath {get{return Path.Combine(Path.GetDirectoryName(pref),"language.txt");}}
 Tile settings;
 ToolTip hints=new ToolTip();
 void InitLanguage(){
   int i=Array.IndexOf(Codes,CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
   language=i<0?1:i;
   try{if(File.Exists(LanguagePath)){
     int saved=Array.IndexOf(Codes,File.ReadAllText(LanguagePath).Trim());
     if(saved>=0){language=saved;return;}
   }}catch(IOException){}
   if(Environment.GetCommandLineArgs().Length==1)Shown+=(s,e)=>LanguageDialog(true);
 }
 void RefreshLanguage(){
   hints.SetToolTip(resolution,resolution.AccessibleName=L("Auflösung"));hints.SetToolTip(compression,compression.AccessibleName=L("Kompression"));
   tags.Text=L("Medieninfos")+(edits.Count>0?" ✓":"");DisplaySizes();preview.Text=preview.AccessibleName=L("Größe schätzen");settings.AccessibleName=L("Einstellungen");mode.AccessibleName=L("Design wechseln");
   source.AccessibleName=L("Quelle");target.AccessibleName=L("Zielordner");format.AccessibleName=L("Ausgabeformat");
   hints.SetToolTip(settings,L("Einstellungen")+" · "+L("Sprache"));hints.SetToolTip(mode,L("Design wechseln"));
   update.Text=L("Updates");start.Text=L("Konvertieren");stop.Text=L("Abbrechen");open.Text=L("Ziel öffnen");
   foreach(var b in new[]{update,start,stop,open})b.AccessibleName=b.Text;
   if(bar.Value==0)status.Text=L("Bereit");Invalidate(true);
 }
 void LanguageDialog(bool first){
   using(var d=new Form{Text="ClipHarbor",ClientSize=new Size(400,224),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=card,ForeColor=ink,Font=Font}){
     var heading=new Label{Left=24,Top=18,Width=352,Height=35,Font=new Font("Segoe UI",15,FontStyle.Bold)};
     var caption=new Label{Left=26,Top=62,Width=350,Height=24};
     var list=new ComboBox{Left=26,Top=87,Width=348,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=input,ForeColor=ink,Font=new Font("Segoe UI",12)};
     var ok=new Button{Left=26,Top=151,Width=348,Height=45,FlatStyle=FlatStyle.Flat,BackColor=mint,ForeColor=dark?bg:Color.White,DialogResult=DialogResult.OK};
     ok.FlatAppearance.BorderSize=0;
     list.Items.AddRange(Names);
     list.SelectedIndexChanged+=(s,e)=>{
       int i=list.SelectedIndex;heading.Text=first?"ClipHarbor":Words["Einstellungen"][i];
       caption.Text=Words["Sprache"][i]+(i==1?"":"   /   Language");
       ok.Text=Words["Übernehmen"][i];
     };
     list.SelectedIndex=language;d.Controls.AddRange(new Control[]{heading,caption,list,ok});d.AcceptButton=ok;
     if(d.ShowDialog(this)!=DialogResult.OK)return;
     language=list.SelectedIndex;
     try{Directory.CreateDirectory(Path.GetDirectoryName(pref));File.WriteAllText(LanguagePath,Codes[language]);}catch(Exception ex){Log(ex.Message);}
     RefreshLanguage();if(first)log.Clear();Log(L("Sprache")+"   ·   "+Names[language]);
   }
 }
}





