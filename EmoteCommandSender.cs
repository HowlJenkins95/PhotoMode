using System;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Controls.Intern;
using WindowsInput;
using VirtualKeyShort = Blish_HUD.Controls.Extern.VirtualKeyShort;

namespace PhotoMode {
    /// <summary>
    /// Replica el flujo utilizado por Emote Tome: abre el chat con Return,
    /// limpia la línea con Ctrl+A y escribe el comando mediante TextEntry.
    /// No utiliza SendInput propio ni comprueba el foco de la ventana de GW2.
    /// </summary>
    internal static class EmoteCommandSender {
        public static async Task SendAsync(string command) {
            if (string.IsNullOrWhiteSpace(command))
                throw new ArgumentException("El comando de emote está vacío.");

            string chatCommand = "/" + command.Trim().TrimStart('/');

            // Emote Tome abre el chat solo cuando el campo de texto no está ya activo.
            if (!GameService.Gw2Mumble.UI.IsTextInputFocused) {
                Keyboard.Stroke(VirtualKeyShort.RETURN);
                await Task.Delay(25);
            }

            // Vacía cualquier texto previo para evitar mezclarlo con el comando.
            Keyboard.Press(VirtualKeyShort.CONTROL, true);
            Keyboard.Stroke(VirtualKeyShort.KEY_A, true);
            await Task.Delay(25);
            Keyboard.Release(VirtualKeyShort.CONTROL, true);
            Keyboard.Release(VirtualKeyShort.KEY_A);
            Keyboard.Release(VirtualKeyShort.KEY_D);

            // Es el mismo método de escritura utilizado por Emote Tome 2.0.3.
            var simulator = new InputSimulator();
            simulator.Keyboard.TextEntry(chatCommand);
            await Task.Delay(50);
            Keyboard.Stroke(VirtualKeyShort.RETURN);
        }
    }
}
