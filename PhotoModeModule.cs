using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Input;
using Blish_HUD.Modules;
using Blish_HUD.Modules.Managers;
using Blish_HUD.Settings;
using Gw2Sharp.WebApi;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace PhotoMode {

    [Export(typeof(Module))]
    public class PhotoModeModule : Module {

        private static readonly Logger Logger = Logger.GetLogger<PhotoModeModule>();

        internal static PhotoModeModule Instance;

        #region Service Managers
        internal SettingsManager    SettingsManager    => this.ModuleParameters.SettingsManager;
        internal ContentsManager    ContentsManager    => this.ModuleParameters.ContentsManager;
        internal DirectoriesManager DirectoriesManager => this.ModuleParameters.DirectoriesManager;
        internal Gw2ApiManager      Gw2ApiManager      => this.ModuleParameters.Gw2ApiManager;
        #endregion

        // Ajustes
        private SettingEntry<KeyBinding>  _toggleKey, _photoKey, _gridKey, _frameKey, _timerKey;
        private SettingEntry<KeyBinding>  _gameHideHudKey;
        private SettingEntry<GridType>    _grid;
        private SettingEntry<FrameRatio>  _frame;
        private SettingEntry<PhotoFilter> _filter;
        private SettingEntry<bool>        _showInfo, _hideGameHudOnEnter, _autoHideHudOnPhoto, _showMyNameInPhoto;
        private SettingEntry<int>         _gridOpacity, _barOpacity, _timerSeconds;
        private SettingEntry<float>       _cropZoomSetting, _cropOffsetXSetting, _cropOffsetYSetting;
        private SettingEntry<bool>       _verticalToolbarSetting;
        private SettingEntry<string>      _outlineColorSetting;
        private SettingEntry<string>      _languageSetting;
        private static string _uiLanguage = "en";
        private readonly List<FlagButton> _languageButtons = new List<FlagButton>();
        private SettingEntry<string>      _screensFolder;

        // Interfaz
        private PhotoOverlay   _overlay;
        private CornerIcon     _cornerIcon;
        private Texture2D      _iconTexture;
        private FlatPanel      _toolbar;
        private readonly List<Control> _toolbarButtons = new List<Control>();
        private readonly List<ColorSwatch> _themeSwatches = new List<ColorSwatch>();
        private SettingEntry<int> _themeColor;
        private FlatPanel      _emotePanel;
        private readonly List<FlatButton> _emoteButtons = new List<FlatButton>();
        private FlatButton _btnEmotes, _btnEmotePage, _btnEmotePrevious, _btnEmoteNext;
        private int _emotePage;
        private bool _tempHidEmotes, _tempHidReset;
        private FlatButton _btnPhoto, _btnGrid, _btnFrame, _btnFilter, _btnHud, _btnMyName, _btnFolder, _btnExit;
        private ZoomSlider _zoomSlider;
        private FlatPanel _outlineColorPanel, _resetPanel;
        private Label _resetMessage;
        private FlatButton _resetAccept, _resetCancel;
        private FlatButton _btnOutlineColor, _btnReset, _btnLayoutPosition;
        private SettingEntry<int> _menuScaleSetting;
        private int _menuScaleIndex = 5;
        private float MenuScale => 1.0f + _menuScaleIndex * 0.1f;
        private Color _outlineColor = new Color((int)255, (int)220, (int)110, (int)240);
        private float _cropOffsetX, _cropOffsetY;
        private bool VerticalToolbar => _verticalToolbarSetting != null && _verticalToolbarSetting.Value;
        private float _cropZoom = 1f;
        private float _captureDelayRemaining;
        private float _photoRequestCooldown;

        // Estado general
        private readonly List<Action> _unhookKeys = new List<Action>();
        private readonly List<Control> _hiddenControls = new List<Control>();
        private bool  _active;
        private float _timerRemaining;
        private float _goRemaining;

        // Estado del HUD del juego (se asume visible al entrar en el Modo Foto)
        private bool _gameHudHidden;

        // Estado de la captura
        private enum PhotoStep { Idle, WaitCaptureFrame, CaptureNow }
        private PhotoStep _photoStep = PhotoStep.Idle;

        // Arrastre directo del rectángulo de recorte con el botón izquierdo.
        private bool _draggingCrop;
        private Point _dragStartMouse;
        private Point _dragStartFrame;
        private bool      _tempHidHud;
        private bool _tempPressedMyNameKey;
        private string    _lastPhoto;
        private volatile string _filterResult;
        private volatile string _filterError;

        // Mensaje en pantalla
        private string _status;
        private float  _statusRemaining;

        // Expuesto al overlay
        internal GridType   Grid        => _grid.Value;
        internal FrameRatio Frame       => _frame.Value;
        internal float CropOffsetX => _cropOffsetX;
        internal float CropOffsetY => _cropOffsetY;
        internal float CropZoom => _cropZoom;
        internal Color OutlineColor => _outlineColor;
        internal bool IsDraggingCrop => _draggingCrop;
        internal bool IsFrameInteractionEnabled => _active && _photoStep == PhotoStep.Idle && _frame.Value != FrameRatio.Off;
        internal bool       ShowInfo    => _showInfo.Value;
        internal int        GridOpacity => _gridOpacity.Value;
        internal int        BarOpacity  => _barOpacity.Value;
        internal string     StatusText  => _statusRemaining > 0f ? _status : null;
        internal int        ToolbarBottom => _toolbar == null ? 0 : _toolbar.Location.Y + _toolbar.Height;

        internal string TimerText =>
            _timerRemaining > 0f ? ((int)Math.Ceiling(_timerRemaining)).ToString(CultureInfo.InvariantCulture)
          : _goRemaining    > 0f ? L("Now!", "¡Ya!")
          : null;

        [ImportingConstructor]
        public PhotoModeModule([Import("ModuleParameters")] ModuleParameters moduleParameters) : base(moduleParameters) {
            Instance = this;
        }

        internal static string L(string en, string es) {
            if (_uiLanguage == "en" && en == "Wide rectangle") return "Skills";
            var fr = new Dictionary<string, string> {
                ["Emotes"]="Émoticônes", ["Avatar"]="Avatar", ["Outline color"]="Couleur du contour", ["Outline"]="Contour", ["Folder"]="Dossier", ["Exit"]="Quitter",
                ["Previous"]="Précédent", ["Next"]="Suivant", ["Reset"]="Réinitialiser", ["Confirm reset"]="Cela rétablira les paramètres d’usine. Êtes-vous sûr ?",
                ["Accept"]="Accepter", ["Cancel"]="Annuler", ["Guide"]="Guide", ["Frame"]="Cadre", ["Filter"]="Filtre", ["Yes"]="Oui", ["No"]="Non", ["Show my name"]="Afficher mon nom", ["Hide HUD"]="Masquer le HUD", ["Screen rectangle"]="Écran", ["Circle"]="Cercle", ["Diamond"]="Losange", ["Hexagon"]="Hexagone", ["Heart"]="Cœur",
                ["Take a screenshot"]="Prendre une capture d’écran", ["Toggle the composition guide. Right-click to turn it off."]="Active ou modifie le guide de composition. Clic droit pour le désactiver.", ["Change the photo frame. Right-click to disable it."]="Change le cadre photo. Clic droit pour le désactiver.", ["Choose a photo filter. Right-click for no filter."]="Choisis un filtre photo. Clic droit pour aucun filtre.", ["Choose the frame outline color."]="Choisis la couleur du contour du cadre.", ["Hide the game HUD while taking a photo. Disable this to capture your nameplate."]="Masque l’interface du jeu pendant la photo. Désactive cette option pour capturer ton nom.", ["Hold Alt while capturing to show your character name. This requires Hide HUD to be off."]="Maintiens Alt pendant la capture pour afficher ton nom. Masquer le HUD doit être désactivé.", ["Open the screenshots folder."]="Ouvre le dossier des captures d’écran.", ["Open the emote list."]="Ouvre la liste des émoticônes.", ["Restore the add-on's default settings."]="Restaure les paramètres par défaut du module.", ["Close Photo Mode."]="Ferme le mode photo.", ["Change the menu size (100%–150%)."]="Modifie la taille du menu (100 %–150 %).",
                ["Change the menu background color."]="Changer la couleur de fond du menu.", ["On"]="Activé", ["Off"]="Désactivé", ["Composition guide: "]="Guide de composition : ", ["Photo frame: "]="Cadre photo : ", ["Photo filter: "]="Filtre photo : ", [". Right-click to disable."]=". Clic droit pour désactiver.", [". Right-click for none."]=". Clic droit pour aucun filtre.", ["None"]="Aucun", ["Black & white"]="Noir et blanc", ["Warm"]="Chaud", ["Cool"]="Froid", ["Vivid"]="Vif", ["Thirds"]="Tiers", ["Golden"]="Nombre d’or", ["Center"]="Centre", ["Diagonals"]="Diagonales", ["Grid"]="Grille"
            };
            var de = new Dictionary<string, string> {
                ["Emotes"]="Emotes", ["Avatar"]="Avatar", ["Outline color"]="Umrandungsfarbe", ["Outline"]="Umrandung", ["Folder"]="Ordner", ["Exit"]="Beenden",
                ["Previous"]="Zurück", ["Next"]="Weiter", ["Reset"]="Zurücksetzen", ["Confirm reset"]="Dadurch werden die Werkseinstellungen wiederhergestellt. Möchtest du fortfahren?",
                ["Accept"]="Bestätigen", ["Cancel"]="Abbrechen", ["Guide"]="Raster", ["Frame"]="Rahmen", ["Filter"]="Filter", ["Yes"]="Ja", ["No"]="Nein", ["Show my name"]="Meinen Namen anzeigen", ["Hide HUD"]="HUD ausblenden", ["Screen rectangle"]="Bildschirm", ["Circle"]="Kreis", ["Diamond"]="Raute", ["Hexagon"]="Sechseck", ["Heart"]="Herz",
                ["Take a screenshot"]="Screenshot aufnehmen", ["Toggle the composition guide. Right-click to turn it off."]="Kompositionsraster umschalten. Rechtsklick zum Deaktivieren.", ["Change the photo frame. Right-click to disable it."]="Fotorahmen ändern. Rechtsklick zum Deaktivieren.", ["Choose a photo filter. Right-click for no filter."]="Fotofilter auswählen. Rechtsklick für keinen Filter.", ["Choose the frame outline color."]="Rahmenfarbe auswählen.", ["Hide the game HUD while taking a photo. Disable this to capture your nameplate."]="Spiel-HUD beim Fotografieren ausblenden. Deaktivieren, um deinen Namen aufzunehmen.", ["Hold Alt while capturing to show your character name. This requires Hide HUD to be off."]="Alt während der Aufnahme halten, um deinen Charakternamen anzuzeigen. HUD ausblenden muss deaktiviert sein.", ["Open the screenshots folder."]="Screenshot-Ordner öffnen.", ["Open the emote list."]="Emote-Liste öffnen.", ["Restore the add-on's default settings."]="Standardeinstellungen des Add-ons wiederherstellen.", ["Close Photo Mode."]="Fotomodus schließen.", ["Change the menu size (100%–150%)."]="Menügröße ändern (100 %–150 %).",
                ["Change the menu background color."]="Menühintergrundfarbe ändern.", ["On"]="Ein", ["Off"]="Aus", ["Composition guide: "]="Kompositionsraster: ", ["Photo frame: "]="Fotorahmen: ", ["Photo filter: "]="Fotofilter: ", [". Right-click to disable."]=". Rechtsklick zum Deaktivieren.", [". Right-click for none."]=". Rechtsklick für keinen Filter.", ["None"]="Keine", ["Black & white"]="Schwarzweiß", ["Warm"]="Warm", ["Cool"]="Kalt", ["Vivid"]="Kräftig", ["Thirds"]="Drittel", ["Golden"]="Goldener Schnitt", ["Center"]="Mitte", ["Diagonals"]="Diagonalen", ["Grid"]="Raster"
            };
            if (_uiLanguage == "fr" && fr.ContainsKey(en)) return fr[en];
            if (_uiLanguage == "de" && de.ContainsKey(en)) return de[en];
            if (_uiLanguage == "es") {
                switch (en) {
                    case "Take a screenshot": return "Hacer una captura"; case "Toggle the composition guide. Right-click to turn it off.": return "Activa o cambia la guía de composición. Clic derecho para desactivarla."; case "Change the photo frame. Right-click to disable it.": return "Cambia el marco de la fotografía. Clic derecho para desactivarlo."; case "Choose a photo filter. Right-click for no filter.": return "Selecciona un filtro. Clic derecho para quitarlo."; case "Choose the frame outline color.": return "Selecciona el color del contorno del marco."; case "Hide the game HUD while taking a photo. Disable this to capture your nameplate.": return "Oculta el HUD del juego al hacer la foto. Desactívalo para capturar tu nombre."; case "Hold Alt while capturing to show your character name. This requires Hide HUD to be off.": return "Mantén Alt durante la captura para mostrar tu nombre. Requiere tener Esconder HUD desactivado."; case "Open the screenshots folder.": return "Abre la carpeta de fotografías."; case "Open the emote list.": return "Abre la lista de emotes."; case "Restore the add-on's default settings.": return "Restaura los ajustes predeterminados del complemento."; case "Close Photo Mode.": return "Cierra el Modo Foto."; case "Change the menu size (100%–150%).": return "Cambia el tamaño del menú (100 %–150 %)."; case "Photo Mode": return "Modo Foto"; case "Wide rectangle": return "Habilidades"; case "Screen rectangle": return "Pantalla";
                    case "Change the menu background color.": return "Cambiar el color de fondo del menú."; case "On": return "Activado"; case "Off": return "Desactivado"; case "Composition guide: ": return "Guía de composición: "; case "Photo frame: ": return "Marco de foto: "; case "Photo filter: ": return "Filtro fotográfico: "; case "My name": return "Mi nombre"; case "Other players": return "Otros jugadores"; case "Show my name": return "Mostrar mi nombre"; case "Show other players": return "Mostrar otros jugadores"; case "Hide HUD": return "Esconder HUD"; case "Emotes": return "Emotes"; case "Outline color": return "Color del contorno"; case "Reset": return "Reiniciar"; case "Confirm reset": return "Esto restablecerá los ajustes de fábrica. ¿Estás seguro?"; case "Accept": return "Aceptar"; case "Cancel": return "Cancelar"; case "Previous": return "Anterior"; case "Next": return "Siguiente";
                }
                return es;
            }
            if (_uiLanguage == "fr") {
                switch (en) {
                    case "Photo Mode": return "Mode Photo"; case "Take Photo": return "Prendre une photo";
                    case "Wide rectangle": return "Compétences"; case "Screen rectangle": return "Écran"; case "My name": return "Mon nom"; case "Other players": return "Autres joueurs"; case "Show my name": return "Afficher mon nom"; case "Show other players": return "Afficher les autres joueurs";
                    case "Hide HUD": return "Masquer le HUD"; case "Yes": return "Oui"; case "No": return "Non";
                    case "Guide": return "Guide"; case "Frame": return "Cadre"; case "Filter": return "Filtre";
                    case "Outline": return "Contour"; case "Folder": return "Dossier"; case "Exit": return "Quitter";
                }
            }
            if (_uiLanguage == "de") {
                switch (en) {
                    case "Photo Mode": return "Fotomodus"; case "Take Photo": return "Foto aufnehmen";
                    case "Wide rectangle": return "Fertigkeiten"; case "Screen rectangle": return "Bildschirm"; case "My name": return "Mein Name"; case "Other players": return "Andere Spieler"; case "Show my name": return "Meinen Namen anzeigen"; case "Show other players": return "Andere Spieler anzeigen";
                    case "Hide HUD": return "HUD ausblenden"; case "Yes": return "Ja"; case "No": return "Nein";
                    case "Guide": return "Raster"; case "Frame": return "Rahmen"; case "Filter": return "Filter";
                    case "Outline": return "Umrandung"; case "Folder": return "Ordner"; case "Exit": return "Beenden";
                }
            }
            return en;
        }

        internal static string FilterName(PhotoFilter f) {
            switch (f) {
                case PhotoFilter.BlackAndWhite: return L("Black & white", "Blanco y negro");
                case PhotoFilter.Sepia:         return L("Sepia", "Sepia");
                case PhotoFilter.Warm:          return L("Warm", "Calido");
                case PhotoFilter.Cool:          return L("Cool", "Frio");
                case PhotoFilter.Vivid:         return L("Vivid", "Vivo");
                default:                        return L("None", "Ninguno");
            }
        }

        protected override void DefineSettings(SettingCollection settings) {
            _languageSetting = settings.DefineSetting("Language", "en", () => "Interface language", () => "Select English, Spanish, French or German.");
            _menuScaleSetting = settings.DefineSetting("MenuScale", 100, () => "Menu size", () => "Menu scale from 100% to 150%.");
            _menuScaleIndex = Math.Max(0, Math.Min(5, (_menuScaleSetting.Value - 100) / 10));
            _menuScaleSetting.Value = 100 + _menuScaleIndex * 10;
            _uiLanguage = new[] { "en", "es", "fr", "de" }.Contains(_languageSetting.Value) ? _languageSetting.Value : "en";
            if (_languageSetting.Value != _uiLanguage) _languageSetting.Value = _uiLanguage;
            // --- Atajos opcionales de este modulo ---
            _toggleKey = settings.DefineSetting("ToggleKey", new KeyBinding(ModifierKeys.Alt | ModifierKeys.Shift, Keys.P),
                () => L("Toggle Photo Mode (optional hotkey)", "Activar/desactivar Modo Foto (atajo opcional)"),
                () => L("You can also use the camera icon.", "Tambien puedes usar el icono de la camara."));
            _photoKey = settings.DefineSetting("PhotoKey", new KeyBinding(ModifierKeys.Alt | ModifierKeys.Shift, Keys.F),
                () => L("Take photo (optional hotkey)", "Hacer foto (atajo opcional)"),
                () => L("Only works while Photo Mode is on.", "Solo funciona con el Modo Foto activo."));
            _gridKey = settings.DefineSetting("GridKey", new KeyBinding(ModifierKeys.Alt | ModifierKeys.Shift, Keys.G),
                () => L("Cycle composition guide (optional hotkey)", "Cambiar guia (atajo opcional)"),
                () => L("Cycles through the composition guides.", "Recorre las guias de composicion."));
            _frameKey = settings.DefineSetting("FrameKey", new KeyBinding(ModifierKeys.Alt | ModifierKeys.Shift, Keys.R),
                () => L("Cycle aspect frame (optional hotkey)", "Cambiar marco (atajo opcional)"),
                () => L("Cycles through the aspect ratio frames.", "Recorre los marcos de proporcion."));
            _timerKey = settings.DefineSetting("TimerKey", new KeyBinding(ModifierKeys.Alt | ModifierKeys.Shift, Keys.T),
                () => L("Start / cancel countdown (optional hotkey)", "Cuenta atras (atajo opcional)"),
                () => L("When it reaches zero, the photo is taken.", "Al llegar a cero se hace la foto."));

            // --- Teclas del JUEGO que este modulo pulsa por ti (deben coincidir con las de GW2) ---
            _gameHideHudKey = settings.DefineSetting("GameHideHudKey", new KeyBinding(ModifierKeys.Ctrl | ModifierKeys.Shift, Keys.H),
                () => L("Game key: hide interface", "Tecla del juego: ocultar interfaz"),
                () => L("Must match the key set in the game's options (default Ctrl+Shift+H).", "Debe coincidir con la del juego (por defecto Ctrl+Mayus+H)."));
            // --- Opciones ---
            _grid   = settings.DefineSetting("Grid",   GridType.Off, () => L("Composition guide", "Guia de composicion"), () => L("Guide drawn inside the frame.", "Guia dibujada dentro del marco."));
            _frame  = settings.DefineSetting("Frame",  FrameRatio.Off,        () => L("Aspect frame", "Marco de aspecto"),          () => L("Darkens everything outside the chosen aspect ratio.", "Oscurece lo que queda fuera de la proporcion elegida."));
            _filter = settings.DefineSetting("Filter", PhotoFilter.None,      () => L("Photo filter", "Filtro de foto"),            () => L("Applied to a copy of each photo; the original is kept.", "Se aplica a una copia de cada foto; la original se conserva."));

            _hideGameHudOnEnter = settings.DefineSetting("HideGameHudOnEnter", false, () => L("Hide game interface when entering Photo Mode (not recommended)", "Ocultar interfaz del juego al entrar en Modo Foto (no recomendado)"), () => L("The game and Blish HUD share a global hotkey; the game HUD is hidden only during capture.", "El juego y Blish HUD comparten un atajo global; el HUD se oculta solo durante la captura."));
            _autoHideHudOnPhoto = settings.DefineSetting("AutoHideHudOnPhoto", true, () => L("Hide game interface while taking a photo", "Ocultar interfaz del juego al hacer la foto"),        () => L("If the interface is visible, hides it for the shot and restores it afterwards.", "Si la interfaz esta visible, la oculta para la foto y la restaura despues."));
            _showMyNameInPhoto = settings.DefineSetting("ShowMyNameInPhoto", false, () => L("Show my name in photos", "Mostrar mi nombre en las fotos"), () => L("Temporarily holds Left Alt during capture.", "Mantiene Alt izquierdo durante la captura."));
            _showInfo           = settings.DefineSetting("ShowInfo",           false, () => L("Show camera info", "Mostrar datos de camara"),                   () => L("Shows map, position, heading, pitch and FOV.", "Muestra mapa, posicion, rumbo, inclinacion y FOV."));

            _screensFolder = settings.DefineSetting("ScreensFolder", "", () => L("Screenshots folder (optional)", "Carpeta de capturas (opcional)"), () => L("Leave empty to use Documents\\Guild Wars 2\\Screens.", "Dejala vacia para usar Documentos\\Guild Wars 2\\Screens."));

            _gridOpacity  = settings.DefineSetting("GridOpacity",  70, () => L("Guide opacity (%)", "Opacidad de la guia (%)"),         () => L("Opacity of the composition lines.", "Opacidad de las lineas de composicion."));
            _barOpacity   = settings.DefineSetting("BarOpacity",   85, () => L("Frame bars opacity (%)", "Opacidad de las barras (%)"), () => L("Opacity of the bars outside the aspect frame.", "Opacidad de las barras fuera del marco."));
            _timerSeconds = settings.DefineSetting("TimerSeconds",  5, () => L("Countdown (seconds)", "Cuenta atras (segundos)"),       () => L("Length of the countdown.", "Duracion de la cuenta atras."));
            _cropZoomSetting = settings.DefineSetting("CropZoom", 1f, () => L("Frame size / zoom", "Tamaño del marco / zoom"), () => L("Adjusts the framing size with a slider.", "Ajusta el tamaño del encuadre mediante un deslizador."));
            _cropOffsetXSetting = settings.DefineSetting("CropOffsetX", 0f, () => L("Frame horizontal position", "Posición horizontal del marco"), () => L("Saved framing position.", "Posición del encuadre guardada."));
            _cropOffsetYSetting = settings.DefineSetting("CropOffsetY", 0f, () => L("Frame vertical position", "Posición vertical del marco"), () => L("Saved framing position.", "Posición del encuadre guardada."));
            _verticalToolbarSetting = settings.DefineSetting("VerticalToolbar", false, () => L("Place toolbar on the left", "Colocar la barra a la izquierda"), () => L("Switches between the top and left edge of the screen.", "Alterna entre el borde superior y el lateral izquierdo."));
            _outlineColorSetting = settings.DefineSetting("OutlineColor", "FFFFDC6E", () => L("Frame outline color", "Color del contorno"), () => L("Color used for the framing outline.", "Color utilizado para el contorno del encuadre."));


            _themeColor = settings.DefineSetting("ThemeColor", 0, () => L("Menu color (0-4)", "Color del menú (0-4)"), () => L("Accent color of the menus.", "Color de los menús."));
            _themeColor.SetRange(0, 4);
            Theme.ApplyThemeColor(_themeColor.Value);

            _gridOpacity.SetRange(10, 100);
            _barOpacity.SetRange(0, 100);
            _timerSeconds.SetRange(3, 30);
            _cropZoomSetting.SetRange(0f, 1.5f);
            _cropOffsetXSetting.SetRange(-1f, 1f);
            _cropOffsetYSetting.SetRange(-1f, 1f);
            _cropZoom = _cropZoomSetting.Value;
            _cropOffsetX = _cropOffsetXSetting.Value;
            _cropOffsetY = _cropOffsetYSetting.Value;
            if (_frame.Value == FrameRatio.Ratio239x1) _frame.Value = FrameRatio.Ratio21x9;
            _outlineColor = ParseOutlineColor(_outlineColorSetting.Value);
        }

        protected override void Initialize() { }

        protected override Task LoadAsync() => Task.CompletedTask;

        protected override void OnModuleLoaded(EventArgs e) {
            var screen = GameService.Graphics.SpriteScreen;

            _overlay = new PhotoOverlay(this) {
                Parent  = screen,
                Size    = screen.Size,
                ZIndex  = int.MaxValue / 2,
                Visible = false
            };

            Theme.LoadTextures();
            BuildToolbar();
            // Blish HUD exige acceso exclusivo al GraphicsDevice para crear recursos GPU.
            // El contexto se devuelve automáticamente al terminar el bloque using.
            using (var graphicsContext = GameService.Graphics.LendGraphicsDeviceContext()) {
                _iconTexture = CameraIcon.Create(graphicsContext.GraphicsDevice);
            }
            _cornerIcon = new CornerIcon {
                Icon             = new AsyncTexture2D(_iconTexture),
                BasicTooltipText = L("Photo Mode", "Modo Foto"),
                Parent           = screen
            };
            _cornerIcon.Click += OnToggle;
            GameService.Input.Mouse.LeftMouseButtonReleased += OnLeftMouseReleased;

            Hook(_toggleKey, OnToggle);
            Hook(_photoKey,  (s, a) => { if (_active) TakePhoto(); });
            Hook(_gridKey,   (s, a) => { if (_active) CycleGrid(); });
            Hook(_frameKey,  (s, a) => { if (_active) CycleFrame(); });
            Hook(_timerKey,  (s, a) => { if (_active) ToggleTimer(); });


            base.OnModuleLoaded(e);
        }

        private void BuildToolbar() {
            var screen = GameService.Graphics.SpriteScreen;
            _toolbar = new FlatPanel { Heading = null, ZIndex = int.MaxValue / 2 + 1, Visible = false, Parent = screen };

            // Barra compacta de iconos: cuatro controles a la izquierda, cámara
            // protagonista en el centro y utilidades a la derecha.
            _btnGrid = MakeButton(40, CycleGrid); _btnGrid.Icon = Icon.Grid; _btnGrid.IconOnly = true;
            _btnGrid.RightClicked += (s, e) => { _grid.Value = GridType.Off; RefreshToolbar(); };
            _btnFrame = MakeButton(40, CycleFrame); _btnFrame.Icon = Icon.Frame; _btnFrame.IconOnly = true;
            _btnFrame.RightClicked += (s, e) => { _frame.Value = FrameRatio.Off; _cropZoom = 1f; _cropZoomSetting.Value = 1f; RefreshToolbar(); };
            _btnFilter = MakeButton(40, CycleFilter); _btnFilter.Icon = Icon.Filter; _btnFilter.IconOnly = true;
            _btnFilter.RightClicked += (s, e) => { _filter.Value = PhotoFilter.None; RefreshToolbar(); ScreenTint.Set(PhotoFilter.None); };
            _btnHud = MakeButton(40, ToggleAutoHideHud); _btnHud.Icon = Icon.Hud; _btnHud.IconOnly = true;

            _btnPhoto = MakeButton(58, TakePhoto);
            _btnPhoto.BasicTooltipText = L("Take a screenshot", "Hacer una captura");
            _btnPhoto.Height = 58; _btnPhoto.Icon = Icon.Camera; _btnPhoto.IconOnly = true;
            _btnPhoto.Primary = true; _btnPhoto.Bold = true; _btnPhoto.IconScale = 1.65f;

            _btnOutlineColor = MakeButton(40, ToggleOutlineColorPanel); _btnOutlineColor.Icon = Icon.Outline; _btnOutlineColor.IconOnly = true;
            _btnMyName = MakeButton(40, ToggleMyName); _btnMyName.Icon = Icon.Names; _btnMyName.IconOnly = true;
            _btnEmotes = MakeButton(40, ToggleEmotePanel); _btnEmotes.Icon = Icon.Emote; _btnEmotes.IconOnly = true;
            _btnEmotes.BasicTooltipText = "Emotes";
            _btnFolder = MakeButton(40, OpenFolder); _btnFolder.Icon = Icon.Folder; _btnFolder.IconOnly = true;
            _btnReset = MakeButton(40, ToggleResetPanel); _btnReset.Icon = Icon.Reset; _btnReset.IconOnly = true;
            _btnExit = MakeButton(40, ExitPhotoMode); _btnExit.Icon = Icon.Exit; _btnExit.IconOnly = true;
            _btnLayoutPosition = MakeButton(18, ToggleToolbarPosition); _btnLayoutPosition.Icon = Icon.Position; _btnLayoutPosition.IconOnly = true; _btnLayoutPosition.IconScale = 0.55f;
            _btnLayoutPosition.BasicTooltipText = L("Move toolbar to the left edge / top edge.", "Mover la barra al lateral izquierdo / borde superior.");

            // Banderas para cambiar el idioma de los tooltips y burbujas informativas.
            _languageButtons.Clear();
            string[] languages = { "en", "es", "fr", "de" };
            foreach (string language in languages) {
                string code = language;
                var flag = new FlagButton {
                    Language = code, Size = new Point(19, 14), Parent = _toolbar,
                    BasicTooltipText = code == "en" ? "English" : code == "es" ? "Español" : code == "fr" ? "Français" : "Deutsch",
                    IsSelected = () => _uiLanguage == code
                };
                flag.Click += (s, e) => ChangeLanguage(code);
                _languageButtons.Add(flag);
            }

            // Las muestras de color de la esquina derecha modifican el tinte del fondo.
            _themeSwatches.Clear();
            for (int i = 0; i < Theme.Accents.Length; i++) {
                int index = i;
                var swatch = new ColorSwatch {
                    Color = Theme.Accents[i], Size = new Point(15, 15), Parent = _toolbar,
                    IsSelected = () => _themeColor.Value == index,
                    BasicTooltipText = L("Change the menu background color.", "Cambiar el color de fondo del menú.")
                };
                swatch.Click += (s, e) => {
                    _themeColor.Value = index;
                    Theme.ApplyThemeColor(index);
                    RefreshToolbar();
                };
                _themeSwatches.Add(swatch);
            }
            Theme.ApplyThemeColor(_themeColor.Value);
            UpdateButtonTooltips();
            LayoutToolbar(screen.Size);

            _zoomSlider = new ZoomSlider {
                Size = new Point(260, 30), ZIndex = int.MaxValue / 2 + 1, Visible = false,
                Value = _cropZoom, Parent = screen,
                Changed = v => { _cropZoom = v; _cropZoomSetting.Value = v; }
            };
            BuildEmotePanel();
            BuildOutlineColorPanel();
        }

        // Distribuye la barra dejando los controles secundarios (idioma, color y posición)
        // en una franja propia. Así el selector de posición no ocupa un hueco de acción ni
        // queda recortado al extremo de la barra.
        private void LayoutToolbar(Point screenSize) {
            float scale = MenuScale;
            int small = Math.Max(34, (int)Math.Round(40 * scale));
            int camera = Math.Max(50, (int)Math.Round(58 * scale));
            int gap = Math.Max(4, (int)Math.Round(7 * scale));
            const int headerHeight = 27;
            const int sidePadding = 8;

            if (!VerticalToolbar) {
                Control[] left = { _btnGrid, _btnFrame, _btnFilter, _btnHud, _btnMyName };
                Control[] right = { _btnOutlineColor, _btnEmotes, _btnFolder, _btnReset, _btnExit };
                foreach (Control b in left.Concat(right)) b.Size = new Point(small, small);
                _btnPhoto.Size = new Point(camera, camera);
                _btnLayoutPosition.Size = new Point(18, 18);

                int leftWidth = left.Length * small + (left.Length - 1) * gap;
                int rightWidth = right.Length * small + (right.Length - 1) * gap;
                int contentWidth = leftWidth + rightWidth + camera + gap * 2;
                int width = Math.Max(320, contentWidth + sidePadding * 2);
                int center = width / 2;
                int rowY = headerHeight + (camera - small) / 2;
                int leftStart = center - camera / 2 - gap - leftWidth;
                for (int i = 0; i < left.Length; i++) left[i].Location = new Point(leftStart + i * (small + gap), rowY);
                _btnPhoto.Location = new Point(center - camera / 2, headerHeight);
                int rightStart = center + camera / 2 + gap;
                for (int i = 0; i < right.Length; i++) right[i].Location = new Point(rightStart + i * (small + gap), rowY);

                for (int i = 0; i < _languageButtons.Count; i++)
                    _languageButtons[i].Location = new Point(7 + i * 22, 5);
                int swatchStart = width - sidePadding - _themeSwatches.Count * 19;
                for (int i = 0; i < _themeSwatches.Count; i++)
                    _themeSwatches[i].Location = new Point(swatchStart + i * 19, 5);
                _btnLayoutPosition.Location = new Point(Math.Max(7 + _languageButtons.Count * 22, swatchStart - 23), 3);
                _toolbar.Size = new Point(width, headerHeight + camera + 8);
            } else {
                Control[] ordered = { _btnGrid, _btnFrame, _btnFilter, _btnHud, _btnMyName, _btnPhoto, _btnOutlineColor, _btnEmotes, _btnFolder, _btnReset, _btnExit };
                foreach (Control b in ordered) b.Size = new Point(b == _btnPhoto ? camera : small, b == _btnPhoto ? camera : small);
                int width = Math.Max(104, small + 20);
                _btnLayoutPosition.Size = new Point(18, 18);
                for (int i = 0; i < _languageButtons.Count; i++)
                    _languageButtons[i].Location = new Point(4 + i * 19, 5);
                _btnLayoutPosition.Location = new Point(width - 22, 3);
                for (int i = 0; i < _themeSwatches.Count; i++)
                    _themeSwatches[i].Location = new Point(4 + i * 19, 25);

                int y = 48;
                for (int i = 0; i < ordered.Length; i++) {
                    Control b = ordered[i];
                    b.Location = new Point((width - b.Width) / 2, y);
                    y += b.Height + gap;
                }
                _toolbar.Size = new Point(width, y + 4);
            }
        }

        private void ToggleToolbarPosition() {
            _verticalToolbarSetting.Value = !_verticalToolbarSetting.Value;
            LayoutToolbar(GameService.Graphics.SpriteScreen.Size);
            PositionToolbar(GameService.Graphics.SpriteScreen.Size);
            RefreshToolbar();
        }

        private void PositionToolbar(Point screenSize) {
            if (VerticalToolbar) _toolbar.Location = new Point(0, Math.Max(0, (screenSize.Y - _toolbar.Height) / 2));
            else _toolbar.Location = new Point(Math.Max(0, (screenSize.X - _toolbar.Width) / 2), 0);
        }

        private void PlaceZoomSlider() {
            bool show = IsFrameInteractionEnabled;
            _zoomSlider.Visible = show;
            if (!show) { _zoomSlider.Release(); return; }
            _zoomSlider.Value = _cropZoom;
            if (_zoomSlider.Dragging) return; // no se mueve bajo el cursor mientras se usa

            var screen = GameService.Graphics.SpriteScreen;
            Rectangle frame = CurrentFrame();
            int x = Math.Max(2, Math.Min(screen.Width - _zoomSlider.Width - 2, frame.Center.X - _zoomSlider.Width / 2));
            int y = frame.Bottom + 8;
            if (y + _zoomSlider.Height > screen.Height - 2) y = frame.Bottom - _zoomSlider.Height - 10;
            if (VerticalToolbar) {
                Rectangle toolbarBounds = new Rectangle(_toolbar.Location.X, _toolbar.Location.Y, _toolbar.Width, _toolbar.Height);
                Rectangle sliderBounds = new Rectangle(x, y, _zoomSlider.Width, _zoomSlider.Height);
                if (toolbarBounds.Intersects(sliderBounds)) x = Math.Min(screen.Width - _zoomSlider.Width - 2, toolbarBounds.Right + 8);
            } else {
                y = Math.Max(y, _toolbar.Location.Y + _toolbar.Height + 8);
            }
            _zoomSlider.Location = new Point(x, y);
        }

        private void BuildOutlineColorPanel() {
            _outlineColorPanel = new FlatPanel {
                Heading = L("Outline color", "Color del contorno"),
                Size = new Point(330, 146), ZIndex = int.MaxValue / 2 + 3,
                Visible = false, Parent = GameService.Graphics.SpriteScreen
            };
            Color[] palette = {
                new Color((int)255, (int)220, (int)110), new Color((int)255, (int)255, (int)255), new Color((int)255, (int)70, (int)70),
                new Color((int)255, (int)145, (int)55), new Color((int)255, (int)235, (int)70), new Color((int)100, (int)220, (int)110),
                new Color((int)50, (int)210, (int)220), new Color((int)70, (int)145, (int)255), new Color((int)150, (int)100, (int)255),
                new Color((int)235, (int)100, (int)210), new Color((int)160, (int)170, (int)185), new Color((int)35, (int)40, (int)50)
            };
            for (int i = 0; i < palette.Length; i++) {
                Color color = palette[i];
                var swatch = new ColorSwatch {
                    Color = color,
                    IsSelected = () => ColorToHex(_outlineColor) == ColorToHex(color),
                    Size = new Point(40, 40),
                    Location = new Point(20 + i % 6 * 50, 40 + i / 6 * 50),
                    BasicTooltipText = "#" + ColorToHex(color),
                    Parent = _outlineColorPanel
                };
                swatch.Click += (s, e) => {
                    _outlineColor = color;
                    _outlineColorSetting.Value = ColorToHex(color);
                    _outlineColorPanel.Hide();
                    RefreshToolbar();
                };
            }
        }

        private Point CenteredBelowToolbar(Control panel) {
            var screen = GameService.Graphics.SpriteScreen;
            return new Point(Math.Max(4, (screen.Width - panel.Width) / 2),
                             Math.Min(_toolbar.Location.Y + _toolbar.Height + 10, Math.Max(4, screen.Height - panel.Height - 4)));
        }

        private void ToggleOutlineColorPanel() {
            if (!_active || _outlineColorPanel == null) return;
            _emotePanel.Hide();
            _outlineColorPanel.Location = CenteredBelowToolbar(_outlineColorPanel);
            _outlineColorPanel.Visible = !_outlineColorPanel.Visible;
            RefreshToolbar();
        }

        private static string ColorToHex(Color color) => color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");

        private static Color ParseOutlineColor(string value) {
            try {
                string hex = (value ?? "").Trim().TrimStart('#');
                if (hex.Length == 8) hex = hex.Substring(2);
                if (hex.Length != 6) return new Color((int)255, (int)220, (int)110, (int)240);
                return new Color((byte)Convert.ToByte(hex.Substring(0, 2), 16), (byte)Convert.ToByte(hex.Substring(2, 2), 16), (byte)Convert.ToByte(hex.Substring(4, 2), 16), (byte)240);
            } catch { return new Color((int)255, (int)220, (int)110, (int)240); }
        }

        private void ToggleResetPanel() {
            if (!_active) return;
            _emotePanel?.Hide(); _outlineColorPanel?.Hide();
            if (_resetPanel == null) BuildResetPanel();
            _resetPanel.Location = CenteredBelowToolbar(_resetPanel);
            _resetPanel.Visible = !_resetPanel.Visible;
            RefreshResetPanel();
        }

        private void BuildResetPanel() {
            _resetPanel = new FlatPanel { Size = new Point(420, 132), ZIndex = int.MaxValue / 2 + 4, Visible = false, Parent = GameService.Graphics.SpriteScreen };
            _resetMessage = new Label { Size = new Point(396, 54), Location = new Point(12, 12), Parent = _resetPanel };
            _resetAccept = new FlatButton { Size = new Point(150, 34), Location = new Point(48, 82), Parent = _resetPanel };
            _resetCancel = new FlatButton { Size = new Point(150, 34), Location = new Point(222, 82), Parent = _resetPanel };
            _resetAccept.Click += (s, e) => { RestoreDefaults(); _resetPanel.Hide(); };
            _resetCancel.Click += (s, e) => _resetPanel.Hide();
            RefreshResetPanel();
        }

        private void RefreshResetPanel() {
            if (_resetPanel == null) return;
            _resetPanel.Heading = L("Reset", "Reiniciar");
            if (_resetMessage != null) _resetMessage.Text = L("Confirm reset", "Esto restablecerá los ajustes de fábrica. ¿Estás seguro?");
            if (_resetAccept != null) _resetAccept.Text = L("Accept", "Aceptar");
            if (_resetCancel != null) _resetCancel.Text = L("Cancel", "Cancelar");
        }

        private void RestoreDefaults() {
            _grid.Value = GridType.Off; _frame.Value = FrameRatio.Off; _filter.Value = PhotoFilter.None;
            _autoHideHudOnPhoto.Value = true; _showMyNameInPhoto.Value = false;
            _showInfo.Value = false; _hideGameHudOnEnter.Value = false;
            _gridOpacity.Value = 70; _barOpacity.Value = 85; _timerSeconds.Value = 5;
            _screensFolder.Value = "";
            _cropZoom = 1f; _cropZoomSetting.Value = 1f; _cropOffsetX = _cropOffsetY = 0f;
            _cropOffsetXSetting.Value = 0f; _cropOffsetYSetting.Value = 0f;
            _verticalToolbarSetting.Value = false;
            _outlineColor = new Color((int)255, (int)220, (int)110, (int)240); _outlineColorSetting.Value = "FFFFDC6E";
            _themeColor.Value = 0; Theme.ApplyThemeColor(0);
            _menuScaleIndex = 0; _menuScaleSetting.Value = 100;
            _languageSetting.Value = "en"; _uiLanguage = "en";
            _emotePage = 0; _outlineColorPanel?.Hide(); _emotePanel?.Hide();
            RefreshToolbar(); LayoutToolbar(GameService.Graphics.SpriteScreen.Size); PositionToolbar(GameService.Graphics.SpriteScreen.Size); RefreshEmotePage();
            SetStatus(L("Settings restored to defaults.", "Ajustes restablecidos."), 4f);
        }

        private void BuildEmotePanel() {
            _emotePanel = new FlatPanel {
                Heading = L("Emotes", "Emotes"), Size = new Point(601, 228), ZIndex = int.MaxValue / 2 + 2,
                Visible = false, Parent = GameService.Graphics.SpriteScreen
            };
            const int pageSize = 16;
            for (int i = 0; i < pageSize; i++) {
                int index = i;
                var button = new FlatButton {
                    Size = new Point(140, 32),
                    Location = new Point(10 + i % 4 * 147, 36 + i / 4 * 36),
                    Parent = _emotePanel
                };
                button.Click += async (s, e) => await RunEmote(index);
                _emoteButtons.Add(button);
            }
             _btnEmotePrevious = new FlatButton { Text = "◀ " + L("Previous", "Anterior"), Size = new Point(100, 28), Location = new Point(10, 188), Parent = _emotePanel };
            _btnEmotePrevious.Click += (s, e) => { _emotePage--; RefreshEmotePage(); };
            _btnEmotePage = new FlatButton { Size = new Point(120, 28), Location = new Point(240, 188), Parent = _emotePanel };
            _btnEmoteNext = new FlatButton { Text = L("Next", "Siguiente") + " ▶", Size = new Point(100, 28), Location = new Point(491, 188), Parent = _emotePanel };
            _btnEmoteNext.Click += (s, e) => { _emotePage++; RefreshEmotePage(); };
            RefreshEmotePage();
        }

        private void ToggleEmotePanel() {
            if (!_active || _emotePanel == null) return;
            _outlineColorPanel.Hide();
            _emotePanel.Location = CenteredBelowToolbar(_emotePanel);
            _emotePanel.Visible = !_emotePanel.Visible;
            if (_emotePanel.Visible) RefreshEmotePage();
        }

        // EmoteCatalog keeps the original Spanish labels for compatibility. Resolve
        // the visible label at render time so an open panel can be translated live.
        private static string EmoteName(EmoteEntry entry) {
            // Todas las entradas del catálogo tienen nombre en los cuatro idiomas.
            // El idioma se consulta cada vez que se pinta/actualiza la página, por lo
            // que también cambia inmediatamente si el selector está abierto.
            var names = new Dictionary<string, string[]> {
                ["beckon"] = new[] { "Hacer señas", "Beckon", "Faire signe", "Heranwinken" },
                ["bow"] = new[] { "Inclinarse", "Bow", "S’incliner", "Verbeugen" },
                ["cheer"] = new[] { "Animar", "Cheer", "Encourager", "Anfeuern" },
                ["cower"] = new[] { "Acobardarse", "Cower", "Se recroqueviller", "Zusammenkauern" },
                ["crossarms"] = new[] { "Cruzar los brazos", "Cross arms", "Croiser les bras", "Arme verschränken" },
                ["cry"] = new[] { "Llorar", "Cry", "Pleurer", "Weinen" },
                ["dance"] = new[] { "Bailar", "Dance", "Danser", "Tanzen" },
                ["facepalm"] = new[] { "Llevarse la mano a la cara", "Facepalm", "Se prendre le visage", "Facepalm" },
                ["kneel"] = new[] { "Arrodillarse", "Kneel", "S’agenouiller", "Knien" },
                ["laugh"] = new[] { "Reír", "Laugh", "Rire", "Lachen" },
                ["no"] = new[] { "No", "No", "Non", "Nein" },
                ["point"] = new[] { "Señalar", "Point", "Pointer", "Zeigen" },
                ["ponder"] = new[] { "Reflexionar", "Ponder", "Réfléchir", "Nachdenken" },
                ["sad"] = new[] { "Triste", "Sad", "Triste", "Traurig" },
                ["salute"] = new[] { "Saludar militarmente", "Salute", "Salut militaire", "Salutieren" },
                ["shrug"] = new[] { "Encogerse de hombros", "Shrug", "Hausser les épaules", "Mit den Schultern zucken" },
                ["sit"] = new[] { "Sentarse", "Sit", "S’asseoir", "Sitzen" },
                ["sleep"] = new[] { "Dormir", "Sleep", "Dormir", "Schlafen" },
                ["surprised"] = new[] { "Sorprendido", "Surprised", "Surpris", "Überrascht" },
                ["talk"] = new[] { "Hablar", "Talk", "Parler", "Sprechen" },
                ["ty"] = new[] { "Dar las gracias", "Thank you", "Remercier", "Danke" },
                ["threaten"] = new[] { "Amenazar", "Threaten", "Menacer", "Bedrohen" },
                ["wave"] = new[] { "Saludar con la mano", "Wave", "Faire coucou", "Winken" },
                ["yes"] = new[] { "Sí", "Yes", "Oui", "Ja" },
                ["bless"] = new[] { "Bendecir", "Bless", "Bénir", "Segnen" },
                ["geargrind"] = new[] { "Corredor", "Gear grind", "Course mécanique", "Zahnradlauf" },
                ["heroic"] = new[] { "Heroico", "Heroic", "Héroïque", "Heroisch" },
                ["hiss"] = new[] { "Bufar", "Hiss", "Siffler", "Zischen" },
                ["magicjuggle"] = new[] { "Malabares mágicos", "Magic juggling", "Jonglerie magique", "Magisches Jonglieren" },
                ["paper"] = new[] { "Papel", "Paper", "Papier", "Papier" },
                ["playdead"] = new[] { "Hacerse el muerto", "Play dead", "Faire le mort", "Totstellen" },
                ["possessed"] = new[] { "Poseído", "Possessed", "Possédé", "Besessen" },
                ["readbook"] = new[] { "Leer un libro", "Read a book", "Lire un livre", "Buch lesen" },
                ["rock"] = new[] { "Piedra", "Rock", "Pierre", "Stein" },
                ["rockout"] = new[] { "Tocar rock", "Rock out", "Jouer du rock", "Abrocken" },
                ["scissors"] = new[] { "Tijeras", "Scissors", "Ciseaux", "Schere" },
                ["serve"] = new[] { "Servir", "Serve", "Servir", "Servieren" },
                ["shiver"] = new[] { "Tiritar", "Shiver", "Frissonner", "Zittern" },
                ["shiverplus"] = new[] { "Tiritar intensamente", "Shiver intensely", "Frissonner fortement", "Stark zittern" },
                ["shuffle"] = new[] { "Barajar", "Shuffle", "Mélanger", "Mischen" },
                ["sipcoffee"] = new[] { "Beber café", "Sip coffee", "Boire du café", "Kaffee trinken" },
                ["step"] = new[] { "Dar un paso", "Step", "Faire un pas", "Schritt" },
                ["stretch"] = new[] { "Estirarse", "Stretch", "S’étirer", "Sich strecken" },
                ["unleash"] = new[] { "Desatar", "Unleash", "Libérer", "Entfesseln" },
                ["petalthrow"] = new[] { "Lanzar pétalos", "Throw petals", "Lancer des pétales", "Blütenblätter werfen" },
                ["breakdance"] = new[] { "Breakdance", "Breakdance", "Breakdance", "Breakdance" },
                ["boogie"] = new[] { "Bailar", "Boogie", "Boogie", "Boogie" },
                ["posecover"] = new[] { "Pose de portada", "Cover pose", "Pose de couverture", "Cover-Pose" },
                ["posehigh"] = new[] { "Pose alta", "High pose", "Pose haute", "Hohe Pose" },
                ["poselow"] = new[] { "Pose baja", "Low pose", "Pose basse", "Tiefe Pose" },
                ["posetwist"] = new[] { "Pose girada", "Twist pose", "Pose torsadée", "Drehpose" },
                ["blowkiss"] = new[] { "Lanzar un beso", "Blow a kiss", "Envoyer un baiser", "Kuss zuwerfen" },
                ["magictrick"] = new[] { "Truco de magia", "Magic trick", "Tour de magie", "Zaubertrick" },
                ["channel"] = new[] { "Canalizar", "Channel", "Canaliser", "Kanalisieren" },
                ["barbecue"] = new[] { "Barbacoa", "Barbecue", "Barbecue", "Grillen" },
                ["drink"] = new[] { "Beber", "Drink", "Boire", "Trinken" },
                ["crabdance"] = new[] { "Baile del cangrejo", "Crab dance", "Danse du crabe", "Krabbentanz" },
                ["shocked"] = new[] { "Impactado", "Shocked", "Choqué", "Geschockt" },
                ["thumbsup"] = new[] { "Pulgar arriba", "Thumbs up", "Pouce levé", "Daumen hoch" },
                ["thumbsdown"] = new[] { "Pulgar abajo", "Thumbs down", "Pouce baissé", "Daumen runter" },
                ["poseheart"] = new[] { "Pose de corazón", "Heart pose", "Pose cœur", "Herzpose" },
                ["posepeace"] = new[] { "Pose de paz", "Peace pose", "Pose de paix", "Friedenspose" },
                ["posesassy"] = new[] { "Pose atrevida", "Sassy pose", "Pose impertinente", "Freche Pose" },
                ["poseshy"] = new[] { "Pose tímida", "Shy pose", "Pose timide", "Schüchterne Pose" },
                ["happydance"] = new[] { "Baile feliz", "Happy dance", "Danse joyeuse", "Fröhlicher Tanz" },
                ["whistle"] = new[] { "Silbar", "Whistle", "Siffler", "Pfeifen" },
                ["masterpiece"] = new[] { "Obra maestra", "Masterpiece", "Chef-d’œuvre", "Meisterwerk" },
                ["transform"] = new[] { "Transformarse", "Transform", "Se transformer", "Verwandeln" },
                ["popcorn"] = new[] { "Palomitas", "Popcorn", "Pop-corn", "Popcorn" },
                ["rank"] = new[] { "Tu rango", "Your rank", "Votre rang", "Dein Rang" },
                ["rank 1"] = new[] { "Conejo", "Rabbit", "Lapin", "Kaninchen" },
                ["rank 10"] = new[] { "Ciervo", "Deer", "Cerf", "Hirsch" },
                ["rank 20"] = new[] { "Dolyak", "Dolyak", "Dolyak", "Dolyak" },
                ["rank 30"] = new[] { "Lobo", "Wolf", "Loup", "Wolf" },
                ["rank 40"] = new[] { "Tigre", "Tiger", "Tigre", "Tiger" },
                ["rank 50"] = new[] { "Oso", "Bear", "Ours", "Bär" },
                ["rank 60"] = new[] { "Tiburón", "Shark", "Requin", "Hai" },
                ["rank 70"] = new[] { "Fénix", "Phoenix", "Phénix", "Phönix" },
                ["rank 80"] = new[] { "Dragón", "Dragon", "Dragon", "Drache" }
            };
            string[] translated;
            if (!names.TryGetValue(entry.Command, out translated)) return entry.Name;
            int languageIndex = _uiLanguage == "es" ? 0 : _uiLanguage == "fr" ? 2 : _uiLanguage == "de" ? 3 : 1;
            return translated[languageIndex];
        }

        private void RefreshEmotePage() {
            if (_emotePanel == null) return;
            const int pageSize = 16;
            int pages = Math.Max(1, (EmoteCatalog.All.Count + pageSize - 1) / pageSize);
            _emotePage = Math.Max(0, Math.Min(pages - 1, _emotePage));
            for (int i = 0; i < _emoteButtons.Count; i++) {
                int index = _emotePage * pageSize + i;
                bool available = index < EmoteCatalog.All.Count;
                _emoteButtons[i].Visible = available;
                if (available) {
                    EmoteEntry entry = EmoteCatalog.All[index];
                    _emoteButtons[i].Text = entry.Icon + "  " + EmoteName(entry);
                }
            }
            if (_btnEmotePage != null) _btnEmotePage.Text = (_emotePage + 1) + " / " + pages;
        }

        private bool _sendingEmote;

        private async Task RunEmote(int pageIndex) {
            if (_sendingEmote) return;
            int index = _emotePage * 16 + pageIndex;
            if (index < 0 || index >= EmoteCatalog.All.Count) return;
            _sendingEmote = true;
            try {
                EmoteEntry entry = EmoteCatalog.All[index];
                await EmoteCommandSender.SendAsync(entry.Command);
                SetStatus(L("Emote sent: ", "Emote enviado: ") + EmoteName(entry), 3f);
            } catch (Exception ex) {
                Logger.Warn(ex, "No se pudo enviar el comando de emote.");
                SetStatus(L("Could not send emote command: ", "No se pudo enviar el emote: ") + ex.Message, 8f);
            } finally {
                _sendingEmote = false;
            }
        }

        // El zoom modifica el tamaño del rectángulo de recorte, no la cámara del juego.
        private void ZoomCrop(float delta) {
            _cropZoom = Math.Max(0f, Math.Min(1.5f, _cropZoom + delta));
            SetStatus(L("Tamaño del marco: ", "Tamaño del marco: ") + Math.Round(_cropZoom * 100f) + "%", 2f);
        }

        private FlatButton MakeButton(int width, Action onClick) {
            var button = new FlatButton { Size = new Point(width, 30), Parent = _toolbar };
            _toolbarButtons.Add(button);
            button.Click += (s, e) => onClick();
            return button;
        }

        private static string FrameName(FrameRatio f) {
            switch (f) {
                case FrameRatio.Off:          return L("None", "No");
                case FrameRatio.AvatarSquare: return L("Avatar", "Avatar");
                case FrameRatio.WideRectangle: return L("Wide rectangle", "Habilidades");
                case FrameRatio.ScreenRectangle: return L("Screen rectangle", "Rectángulo de pantalla");
                case FrameRatio.Circle:       return L("Circle", "Círculo");
                case FrameRatio.Diamond:      return L("Diamond", "Rombo");
                case FrameRatio.Hexagon:      return L("Hexagon", "Hexágono");
                case FrameRatio.Heart:        return L("Heart", "Corazón");
                default:                      return f.ToString().Replace("Ratio", "").Replace('x', ':');
            }
        }

        private static string GridName(GridType g) {
            switch (g) {
                case GridType.RuleOfThirds: return L("Thirds", "Tercios");
                case GridType.GoldenRatio:  return L("Golden", "Áurea");
                case GridType.Center:       return L("Center", "Centro");
                case GridType.Diagonals:    return L("Diagonals", "Diagonales");
                case GridType.Grid:         return L("Grid", "Rejilla");
                default:                    return "No";
            }
        }

        private void RefreshToolbar() {
            if (_toolbar != null) _toolbar.Heading = null;
            if (_btnGrid == null) return;
            _btnGrid.VisualActive = Grid != GridType.Off;
            _btnGrid.VisualDisabled = Grid == GridType.Off;
            _btnGrid.IconTint = Grid == GridType.Off ? new Color((int)135, (int)145, (int)160) : new Color((int)105, (int)205, (int)235);
            _btnFrame.VisualActive = Frame != FrameRatio.Off;
            _btnFrame.VisualDisabled = Frame == FrameRatio.Off;
            _btnFrame.IconTint = Frame == FrameRatio.Off ? new Color((int)135, (int)145, (int)160) : new Color((int)225, (int)190, (int)105);
            _btnFilter.VisualActive = _filter.Value != PhotoFilter.None;
            _btnHud.VisualActive = _autoHideHudOnPhoto.Value;
            _btnHud.VisualDisabled = !_autoHideHudOnPhoto.Value;
            _btnMyName.VisualActive = _showMyNameInPhoto.Value;
            _btnMyName.VisualDisabled = !_showMyNameInPhoto.Value;
            _btnOutlineColor.VisualActive = _outlineColorPanel != null && _outlineColorPanel.Visible;
            _btnOutlineColor.IconTint = _outlineColor;
            if (_btnLayoutPosition != null) {
                _btnLayoutPosition.VisualActive = VerticalToolbar;
                _btnLayoutPosition.BasicTooltipText = VerticalToolbar
                    ? L("Move toolbar to the top edge.", "Mover la barra al borde superior.")
                    : L("Move toolbar to the left edge.", "Mover la barra al lateral izquierdo.");
            }
            _btnFilter.IconTint = FilterTint(_filter.Value);
            _btnGrid.BasicTooltipText = L("Composition guide: ", "Guía de composición: ") + GridName(Grid) + L(". Right-click to disable.", ". Clic derecho para desactivar.");
            _btnFrame.BasicTooltipText = L("Photo frame: ", "Marco: ") + FrameName(Frame) + L(". Right-click to disable.", ". Clic derecho para desactivar.");
            _btnFilter.BasicTooltipText = L("Photo filter: ", "Filtro: ") + FilterName(_filter.Value) + L(". Right-click for none.", ". Clic derecho para quitarlo.");
            _btnHud.BasicTooltipText = L("Automatically hide game HUD when taking a photo: ", "Ocultar HUD al hacer la foto: ") + (_autoHideHudOnPhoto.Value ? L("On", "Activado") : L("Off", "Desactivado"));
            _btnMyName.BasicTooltipText = L("Show your character name in the photo: ", "Mostrar tu nombre en la foto: ") + (_showMyNameInPhoto.Value ? L("On", "Activado") : L("Off", "Desactivado"));
        }

        private static Color FilterTint(PhotoFilter filter) {
            switch (filter) {
                case PhotoFilter.BlackAndWhite: return new Color((int)190, (int)190, (int)190);
                case PhotoFilter.Sepia: return new Color((int)205, (int)155, (int)95);
                case PhotoFilter.Warm: return new Color((int)255, (int)145, (int)85);
                case PhotoFilter.Cool: return new Color((int)100, (int)175, (int)255);
                case PhotoFilter.Vivid: return new Color((int)100, (int)235, (int)175);
                default: return new Color((int)190, (int)198, (int)210);
            }
        }

        private void UpdateButtonTooltips() {
            // BasicTooltipText de Blish HUD muestra la burbuja tras mantener el cursor.
            if (_btnPhoto != null) _btnPhoto.BasicTooltipText = L("Take a screenshot", "Hacer una captura");
            if (_btnGrid != null) _btnGrid.BasicTooltipText = L("Toggle the composition guide. Right-click to turn it off.", "Activa o cambia la guía de composición. Clic derecho para desactivarla.");
            if (_btnFrame != null) _btnFrame.BasicTooltipText = L("Change the photo frame. Right-click to disable it.", "Cambia el marco de la fotografía. Clic derecho para desactivarlo.");
            if (_btnFilter != null) _btnFilter.BasicTooltipText = L("Choose a photo filter. Right-click for no filter.", "Selecciona un filtro. Clic derecho para quitarlo.");
            if (_btnOutlineColor != null) _btnOutlineColor.BasicTooltipText = L("Choose the frame outline color.", "Selecciona el color del contorno del marco.");
            if (_btnHud != null) _btnHud.BasicTooltipText = L("Hide the game HUD while taking a photo. Disable this to capture your nameplate.", "Oculta el HUD del juego al hacer la foto. Desactívalo para capturar tu nombre.");
            if (_btnMyName != null) _btnMyName.BasicTooltipText = L("Hold Alt while capturing to show your character name. This requires Hide HUD to be off.", "Mantiene Alt durante la captura para mostrar tu nombre. Requiere tener Esconder HUD desactivado.");
            if (_btnFolder != null) _btnFolder.BasicTooltipText = L("Open the screenshots folder.", "Abre la carpeta de fotografías.");
            if (_btnEmotes != null) _btnEmotes.BasicTooltipText = L("Open the emote list.", "Abre la lista de emotes.");
            if (_btnReset != null) _btnReset.BasicTooltipText = L("Restore the add-on's default settings.", "Restaura los ajustes predeterminados del complemento.");
            if (_btnExit != null) _btnExit.BasicTooltipText = L("Close Photo Mode.", "Cierra el Modo Foto.");
        }

        private void ChangeLanguage(string code) {
            if (_languageSetting == null || !new[] { "es", "en", "fr", "de" }.Contains(code)) return;
            _uiLanguage = code; _languageSetting.Value = code; RefreshToolbar();
            if (_btnFolder != null) _btnFolder.BasicTooltipText = L("Folder", "Carpeta");
            if (_btnEmotes != null) _btnEmotes.BasicTooltipText = L("Emotes", "Emotes");
            if (_btnReset != null) _btnReset.BasicTooltipText = L("Reset", "Reiniciar");
            if (_btnMyName != null) _btnMyName.BasicTooltipText = L("Show my name", "Mostrar mi nombre");
            if (_btnExit != null) _btnExit.BasicTooltipText = L("Exit", "Salir");
            UpdateButtonTooltips();
            // Refresh every already-created submenu immediately. Do not wait for it
            // to be closed/reopened: language changes apply to the visible UI too.
            if (_outlineColorPanel != null) _outlineColorPanel.Heading = L("Outline color", "Color del contorno");
            if (_emotePanel != null) {
                _emotePanel.Heading = L("Emotes", "Emotes");
                if (_btnEmotePrevious != null) _btnEmotePrevious.Text = "◀ " + L("Previous", "Anterior");
                if (_btnEmoteNext != null) _btnEmoteNext.Text = L("Next", "Siguiente") + " ▶";
                RefreshEmotePage();
            }
            if (_resetPanel != null) RefreshResetPanel();
        }

        private static void SetText(FlatButton button, string text) {
            if (button != null) button.Text = text;
        }

        protected override void Update(GameTime gameTime) {
            if (_overlay == null) return;

            var screenSize = GameService.Graphics.SpriteScreen.Size;
            if (_overlay.Size != screenSize) _overlay.Size = screenSize;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (_active) {
                RefreshToolbar();
                LayoutToolbar(screenSize);
                PositionToolbar(screenSize);
            }

            if (_statusRemaining > 0f) _statusRemaining -= dt;
            if (_photoRequestCooldown > 0f) _photoRequestCooldown = Math.Max(0f, _photoRequestCooldown - dt);

            if (_filterResult != null) {
                _lastPhoto = _filterResult;
                SetStatus(L("Filtered photo saved: ", "Foto con filtro guardada: ") + _filterResult, 20f);
                _filterResult = null;
            }
            if (_filterError != null) {
                SetStatus(L("Filter failed: ", "Error en el filtro: ") + _filterError, 20f);
                _filterError = null;
            }

            // Cuenta atras: al llegar a cero se hace la foto
            if (_timerRemaining > 0f) {
                _timerRemaining -= dt;
                if (_timerRemaining <= 0f) {
                    _timerRemaining = 0f;
                    _goRemaining    = 1.5f;
                    TakePhoto();
                }
            } else if (_goRemaining > 0f) {
                _goRemaining -= dt;
            }

            if (_cropZoomSetting != null && Math.Abs(_cropZoom - _cropZoomSetting.Value) > 0.001f) {
                _cropZoom = _cropZoomSetting.Value;
            }
            if (_outlineColorSetting != null) {
                Color saved = ParseOutlineColor(_outlineColorSetting.Value);
                if (saved != _outlineColor) _outlineColor = saved;
            }
            UpdateCropDrag();
            _zoomSlider.Follow();
            PlaceZoomSlider();

            // Procesa la captura diferida. Sin esta llamada TakePhoto() ocultaba
            // la interfaz y dejaba _photoStep en WaitCaptureFrame, pero nunca
            // llegaba a CaptureGameWindow().
            UpdatePhoto(dt);

            bool preview = _active && _photoStep == PhotoStep.Idle && GameService.GameIntegration.Gw2Instance.Gw2HasFocus;
            ScreenTint.Set(preview ? _filter.Value : PhotoFilter.None);
        }

        protected override void Unload() {
            if (_active) {
                _photoStep = PhotoStep.Idle;
                if (_gameHudHidden) ToggleGameHud();
            }

            foreach (var unhook in _unhookKeys) unhook();
            _unhookKeys.Clear();
            RestoreHiddenUi();
            GameService.Input.Mouse.LeftMouseButtonReleased -= OnLeftMouseReleased;

            if (_cornerIcon != null) _cornerIcon.Click -= OnToggle;
            ScreenTint.Shutdown();
            _cornerIcon?.Dispose();
            _cornerIcon = null;

            _iconTexture?.Dispose();
            _iconTexture = null;

            _zoomSlider?.Dispose();
            _toolbar?.Dispose();
            _toolbarButtons.Clear();
            _languageButtons.Clear();
            _toolbar = null;
            _outlineColorPanel?.Dispose();
            _outlineColorPanel = null;
            _resetPanel?.Dispose();
            _resetPanel = null;

            _emotePanel?.Dispose();
            _emotePanel = null;
            _emoteButtons.Clear();

            _overlay?.Dispose();
            _overlay = null;

            Instance = null;
        }

        // ---------- Acciones ----------

        private void OnToggle(object sender, EventArgs e) {
            if (_active) ExitPhotoMode(); else EnterPhotoMode();
        }

        private void CycleGrid()   { _grid.Value   = Next(_grid.Value); }
        private void CycleFrame()  {
            FrameRatio next = Next(_frame.Value);
            if (next == FrameRatio.Ratio239x1) next = Next(next);
            _frame.Value = next;
        }
        private void CycleFilter() { _filter.Value = Next(_filter.Value); }

        private void ToggleTimer() {
            if (_timerRemaining > 0f) {
                _timerRemaining = 0f;
                _goRemaining    = 0f;
            } else {
                _goRemaining    = 0f;
                _timerRemaining = _timerSeconds.Value;
            }
        }

        private void EnterPhotoMode() {
            _active        = true;
            _gameHudHidden = false; // se asume que el HUD esta visible al entrar

            _overlay.Show();
            RefreshToolbar();
            _toolbar.Show();

            // No pulsar Ctrl+Shift+H al entrar: Blish HUD usa esa misma combinación
            // para ocultar su propia ventana, incluidos los controles de este módulo.
        }

        private void ExitPhotoMode() {
            _active         = false;
            _timerRemaining = 0f;
            _goRemaining    = 0f;
            _photoStep      = PhotoStep.Idle;
            _tempHidHud     = false;
            EndCropDrag();

            if (_gameHudHidden) ToggleGameHud(); // devolver el HUD del juego

            ScreenTint.Set(PhotoFilter.None);
            _toolbar?.Hide();
            _overlay?.Hide();
            _zoomSlider?.Hide();
            _emotePanel?.Hide();
            _outlineColorPanel?.Hide();
            _resetPanel?.Hide();
            RestoreHiddenUi();
        }

        // Los demás módulos permanecen visibles mientras PhotoMode está abierto.
        // Se ocultan únicamente durante la captura, porque CopyFromScreen captura
        // el escritorio compuesto y podría incluir sus ventanas en la fotografía.
        private void HideOtherBlishUiForCapture() {
            RestoreHiddenUi();
            foreach (Control c in GameService.Graphics.SpriteScreen.Children.ToList()) {
                if (c == _overlay || c == _toolbar || c == _cornerIcon || c == _emotePanel || c == _outlineColorPanel || c == _resetPanel || !c.Visible) continue;
                try {
                    c.Visible = false;
                    _hiddenControls.Add(c);
                } catch (Exception ex) {
                    Logger.Debug(ex, "No se pudo ocultar temporalmente un control de otro módulo.");
                }
            }
        }

        private void RestoreHiddenUi() {
            foreach (Control c in _hiddenControls) {
                try {
                    if (c.Parent != null) c.Visible = true;
                } catch (Exception ex) {
                    Logger.Debug(ex, "No se pudo restaurar un control.");
                }
            }
            _hiddenControls.Clear();
        }

        // ---------- HUD del juego ----------

        private void ToggleAutoHideHud() {
            if (_photoStep != PhotoStep.Idle) return;
            _autoHideHudOnPhoto.Value = !_autoHideHudOnPhoto.Value;
            SetStatus(L("Auto-hide game HUD on photo: ", "Ocultar HUD al fotografiar: ") + (_autoHideHudOnPhoto.Value ? L("On", "Si") : L("Off", "No")), 4f);
            RefreshToolbar();
        }

        private void ToggleMyName() { _showMyNameInPhoto.Value = !_showMyNameInPhoto.Value; RefreshToolbar(); }

        private void ToggleGameHud() {
            SendKeyBinding(_gameHideHudKey.Value);
            _gameHudHidden = !_gameHudHidden;
        }

        // ---------- Hacer foto ----------

        private void TakePhoto() {
            if (!_active || _photoStep != PhotoStep.Idle || _photoRequestCooldown > 0f) return;

            // Evita dobles activaciones por botón + atajo o eventos repetidos del ratón.
            _photoRequestCooldown = 0.9f;
            EndCropDrag();
            // La interfaz propia se oculta siempre, aunque no se oculte el HUD del juego.
            _tempHidEmotes = _emotePanel != null && _emotePanel.Visible;
            _tempHidReset = _resetPanel != null && _resetPanel.Visible;
            _emotePanel?.Hide();
            _outlineColorPanel?.Hide();
            _resetPanel?.Hide();
            _toolbar?.Hide();
            _overlay?.Hide();
            _zoomSlider?.Hide();
            ScreenTint.Set(PhotoFilter.None); // el filtro se aplica al archivo, no dos veces

            _tempHidHud = _autoHideHudOnPhoto.Value && !_gameHudHidden && !_showMyNameInPhoto.Value;
            if (_tempHidHud) ToggleGameHud();
            if (_showMyNameInPhoto.Value) {
                Blish_HUD.Controls.Intern.Keyboard.Press((Blish_HUD.Controls.Extern.VirtualKeyShort)0xA4, true); // Left Alt
                _tempPressedMyNameKey = true;
            }

            // Los addons permanecen visibles durante todo el Modo Foto y se ocultan
            // solo durante los fotogramas previos a la captura para no aparecer en el PNG.
            HideOtherBlishUiForCapture();
            Logger.Info("Foto: captura solicitada (ocultar HUD: {hide}).", _tempHidHud);
            StartCapture();
        }

        // El overlay solo captura el ratón sobre el tirador (o durante un arrastre);
        // en el resto de la pantalla los clics llegan al juego. Los paneles del módulo
        // tienen un ZIndex superior, así que Blish HUD les da prioridad automáticamente.
        internal bool ShouldCaptureCropMouse() {
            if (!IsFrameInteractionEnabled) return false;
            return _draggingCrop || CropHandleBounds(CurrentFrame()).Contains(GameService.Input.Mouse.Position);
        }

        private Rectangle CurrentFrame() {
            var screen = GameService.Graphics.SpriteScreen;
            return FrameMath.Fit(new Rectangle(0, 0, screen.Width, screen.Height),
                                 _frame.Value, _cropOffsetX, _cropOffsetY, _cropZoom);
        }

        internal Rectangle CropHandleBounds(Rectangle frame) {
            const int size = 38;
            var screen = GameService.Graphics.SpriteScreen;
            int x = Math.Max(2, Math.Min(screen.Width - size - 2, frame.Center.X - size / 2));
            int y = Math.Max(2, Math.Min(screen.Height - size - 2, frame.Top - size - 7));

            // Si la barra taparía el tirador, se coloca debajo de ella.
            if (_toolbar != null && _toolbar.Visible) {
                var bar = new Rectangle(_toolbar.Location.X, _toolbar.Location.Y, _toolbar.Width, _toolbar.Height);
                if (bar.Intersects(new Rectangle(x, y, size, size)))
                    y = Math.Max(frame.Top + 8, bar.Bottom + 8);
            }
            return new Rectangle(x, y, size, size);
        }

        /// <summary>
        /// Lo llama el overlay al pulsar el botón izquierdo. No se puede usar
        /// Mouse.GetState(): Blish HUD bloquea esa pulsación para que no llegue al juego.
        /// </summary>
        internal void BeginCropDrag() {
            if (!IsFrameInteractionEnabled) return;
            Point mouse = GameService.Input.Mouse.Position;
            Rectangle frame = CurrentFrame();
            if (!CropHandleBounds(frame).Contains(mouse)) return;

            // Un marco que ocupa toda la pantalla no tiene hacia dónde moverse.
            var screen = GameService.Graphics.SpriteScreen;
            if (screen.Width - frame.Width < 20 && screen.Height - frame.Height < 20) {
                _cropZoom = 0.85f;
                _cropZoomSetting.Value = _cropZoom;
                SetStatus(L("Frame reduced to 85% so it can be moved.", "Marco reducido al 85% para poder moverlo."), 4f);
                frame = CurrentFrame();
            }

            _dragStartMouse = mouse;
            _dragStartFrame = frame.Location;
            _draggingCrop = true;
        }

        private void EndCropDrag() => _draggingCrop = false;


        private void OnLeftMouseReleased(object sender, MouseEventArgs e) { EndCropDrag(); _zoomSlider?.Release(); }

        private void UpdateCropDrag() {
            if (!_draggingCrop) return;
            if (!IsFrameInteractionEnabled) { EndCropDrag(); return; }

            var screen = GameService.Graphics.SpriteScreen;
            Point mouse = GameService.Input.Mouse.Position;
            Rectangle frame = CurrentFrame();
            int slackX = Math.Max(0, screen.Width - frame.Width);
            int slackY = Math.Max(0, screen.Height - frame.Height);

            // Posición absoluta desde el inicio del arrastre, limitada a la pantalla.
            int x = Math.Max(0, Math.Min(slackX, _dragStartFrame.X + mouse.X - _dragStartMouse.X));
            int y = Math.Max(0, Math.Min(slackY, _dragStartFrame.Y + mouse.Y - _dragStartMouse.Y));
            _cropOffsetX = (x - slackX / 2) / (float)Math.Max(1, screen.Width);
            _cropOffsetY = (y - slackY / 2) / (float)Math.Max(1, screen.Height);
            _cropOffsetXSetting.Value = _cropOffsetX;
            _cropOffsetYSetting.Value = _cropOffsetY;
        }

        private void StartCapture() {
            // Deja que GW2 procese el atajo de ocultar HUD y que se rendericen
            // varios fotogramas sin la interfaz antes de leer la pantalla.
            // El estado sigue bloqueado durante toda la espera y la captura,
            // evitando que un segundo evento (botón/atajo) genere otra foto.
            _captureDelayRemaining = _showMyNameInPhoto.Value ? 0.40f : 0.12f;
            _photoStep = PhotoStep.WaitCaptureFrame;
        }

        private void UpdatePhoto(float dt) {
            if (_photoStep == PhotoStep.WaitCaptureFrame) {
                _photoStep = PhotoStep.CaptureNow;
                return;
            }
            if (_photoStep == PhotoStep.CaptureNow) {
                _captureDelayRemaining -= dt;
                if (_captureDelayRemaining <= 0f) CaptureGameWindow();
            }
        }

        private void CaptureGameWindow() {
            try {
                // Captura la ventana del juego directamente; no simula Impr Pant,
                // por lo que Windows no puede abrir Recortes.
                var screen = GameService.Graphics.SpriteScreen;
                var screenBounds = new Microsoft.Xna.Framework.Rectangle(0, 0, screen.Width, screen.Height);
                var frame = FrameMath.Fit(screenBounds, _frame.Value, _cropOffsetX, _cropOffsetY, _cropZoom);
                string path = PhotoCapture.CaptureForegroundWindow(ScreensDirectory(), frame, screenBounds, _frame.Value);
                _lastPhoto = path;
                Logger.Info("Foto: resultado {path}.", path);
                if (path == null) {
                    SetStatus(L("Capture failed. Make sure Guild Wars 2 is the foreground window and running in windowed/borderless mode.",
                                "No se pudo capturar. Asegurate de que Guild Wars 2 esta en primer plano y en modo ventana/sin bordes."), 18f);
                } else {
                    ApplySelectedFilter(path);
                }
            } catch (Exception ex) {
                Logger.Warn(ex, "Error capturando la ventana del juego.");
                SetStatus(L("Screenshot failed: ", "Error al capturar: ") + ex.Message, 18f);
            } finally {
                RestoreHiddenUi();
                if (_tempPressedMyNameKey) { Blish_HUD.Controls.Intern.Keyboard.Release((Blish_HUD.Controls.Extern.VirtualKeyShort)0xA4, true); _tempPressedMyNameKey = false; }
                if (_tempHidHud) {
                    _tempHidHud = false;
                    ToggleGameHud(); // restaura HUD del juego y vuelve a mostrar Blish HUD
                }
                if (_active && _toolbar != null) _toolbar.Show();
                if (_active && _overlay != null) _overlay.Show();
                if (_active && _tempHidEmotes && _emotePanel != null) _emotePanel.Show();
                if (_active && _tempHidReset && _resetPanel != null) _resetPanel.Show();
                _tempHidEmotes = false;
                _tempHidReset = false;
                _photoStep = PhotoStep.Idle;
            }
        }

        private void ApplySelectedFilter(string path) {
            var filter = _filter.Value;
            if (filter == PhotoFilter.None) {
                SetStatus(L("Photo saved: ", "Foto guardada: ") + path, 15f);
                return;
            }

            SetStatus(L("Applying filter...", "Aplicando filtro..."), 30f);
            Task.Run(() => {
                try {
                    string filtered = PhotoFilters.Apply(path, filter);
                    _filterResult = filtered;
                } catch (Exception ex) {
                    Logger.Warn(ex, "No se pudo aplicar el filtro.");
                    _filterError = ex.Message;
                }
            });
        }

        private string ScreensDirectory() {
            string custom = _screensFolder.Value;
            if (!string.IsNullOrWhiteSpace(custom)) return custom.Trim();

            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Guild Wars 2", "Screens");
        }

        private void OpenFolder() {
            try {
                if (_lastPhoto != null && File.Exists(_lastPhoto)) {
                    Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + _lastPhoto + "\"") { UseShellExecute = true });
                    return;
                }

                string dir = ScreensDirectory();
                if (Directory.Exists(dir)) {
                    Process.Start(new ProcessStartInfo("explorer.exe", "\"" + dir + "\"") { UseShellExecute = true });
                } else {
                    SetStatus(L("The screenshots folder doesn't exist yet: ", "La carpeta de capturas aun no existe: ") + dir, 10f);
                }
            } catch (Exception ex) {
                Logger.Warn(ex, "No se pudo abrir la carpeta.");
            }
        }

        private void SetStatus(string text, float seconds) {
            _status          = text;
            _statusRemaining = seconds;
        }

        // ---------- Envio de teclas al juego ----------

        /// <summary>Pulsa una sola vez la combinacion configurada (la misma que pulsarias tu a mano).</summary>
        private static void SendKeyBinding(KeyBinding binding) {
            var modifiers = new List<Blish_HUD.Controls.Extern.VirtualKeyShort>();

            if (binding.ModifierKeys.HasFlag(ModifierKeys.Ctrl))  modifiers.Add((Blish_HUD.Controls.Extern.VirtualKeyShort)0xA2); // Ctrl izq.
            if (binding.ModifierKeys.HasFlag(ModifierKeys.Shift)) modifiers.Add((Blish_HUD.Controls.Extern.VirtualKeyShort)0xA0); // Mayus izq.
            if (binding.ModifierKeys.HasFlag(ModifierKeys.Alt))   modifiers.Add((Blish_HUD.Controls.Extern.VirtualKeyShort)0xA4); // Alt izq.

            foreach (var m in modifiers) Blish_HUD.Controls.Intern.Keyboard.Press(m, true);

            // Los valores de Keys (XNA) coinciden con los codigos de tecla virtuales de Windows.
            Blish_HUD.Controls.Intern.Keyboard.Stroke((Blish_HUD.Controls.Extern.VirtualKeyShort)(int)binding.PrimaryKey, true);

            for (int i = modifiers.Count - 1; i >= 0; i--) Blish_HUD.Controls.Intern.Keyboard.Release(modifiers[i], true);
        }

        // ---------- Datos de camara (MumbleLink) ----------

        internal string[] GetInfoLines() {
            var mumble = GameService.Gw2Mumble;

            if (!mumble.IsAvailable) {
                return new[] { L("Waiting for MumbleLink...", "Esperando a MumbleLink...") };
            }

            Vector3 pos = mumble.PlayerCharacter.Position;
            Vector3 fwd = mumble.PlayerCamera.Forward;

            float heading = MathHelper.ToDegrees((float)Math.Atan2(fwd.X, fwd.Y));
            if (heading < 0f) heading += 360f;

            float pitch = MathHelper.ToDegrees((float)Math.Asin(MathHelper.Clamp(fwd.Z, -1f, 1f)));
            float fov   = MathHelper.ToDegrees(mumble.PlayerCamera.FieldOfView);

            var ci = CultureInfo.InvariantCulture;

            return new[] {
                $"{L("Map", "Mapa")}: {mumble.CurrentMap.Id}   {L("Guide", "Guia")}: {Grid}   {L("Frame", "Marco")}: {Frame}",
                $"{L("Position", "Posicion")}: {pos.X.ToString("0.0", ci)}, {pos.Y.ToString("0.0", ci)}, {pos.Z.ToString("0.0", ci)}",
                $"{L("Heading", "Rumbo")}: {heading.ToString("0", ci)}°   {L("Pitch", "Inclinacion")}: {pitch.ToString("0", ci)}°   FOV: {fov.ToString("0", ci)}°"
            };
        }

        // ---------- Utilidades ----------

        private static T Next<T>(T value) where T : struct, Enum {
            var all = (T[])Enum.GetValues(typeof(T));
            return all[(Array.IndexOf(all, value) + 1) % all.Length];
        }

        private void Hook(SettingEntry<KeyBinding> setting, EventHandler<EventArgs> handler) {
            var binding = setting.Value;
            binding.Enabled    = true;
            binding.Activated += handler;
            _unhookKeys.Add(() => {
                binding.Activated -= handler;
                binding.Enabled = false;
            });
        }
    }
}
