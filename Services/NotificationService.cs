using StardewValley;
using FarmKeep.Config;

namespace FarmKeep.Services;

/// <summary>Displays localized in-game HUD notifications respecting ModConfig.ShowNotifications.</summary>
public sealed class NotificationService
{
    private readonly Func<ModConfig> _configProvider;

    public NotificationService(Func<ModConfig> configProvider)
    {
        this._configProvider = configProvider;
    }

    public void ShowInfo(string message)
    {
        if (!this._configProvider().ShowNotifications)
            return;

        Game1.addHUDMessage(new HUDMessage(message, HUDMessage.newQuest_type));
    }

    public void ShowSuccess(string message)
    {
        if (!this._configProvider().ShowNotifications)
            return;

        Game1.addHUDMessage(new HUDMessage(message, HUDMessage.achievement_type));
    }

    public void ShowWarning(string message)
    {
        if (!this._configProvider().ShowNotifications)
            return;

        Game1.addHUDMessage(new HUDMessage(message, HUDMessage.error_type));
    }
}
