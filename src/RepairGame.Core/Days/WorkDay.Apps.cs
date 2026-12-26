using RepairGame.Core.Accessories;
using RepairGame.Core.Apps;
using RepairGame.Core.Shop;

namespace RepairGame.Core.Days;

/// <summary>Customers who need help with what is on the phone, and not with the phone itself.</summary>
public partial class WorkDay
{
    /// <summary>Not on the first day, when everything else is new.</summary>
    public const int AppHelpFromDay = 2;

    /// <summary>A wrong "it's done" makes the customer a little less generous.</summary>
    public const int AppHelpDiscount = 20;
    public const int LowestAppHelpPrice = 29;

    /// <summary>Copying the photos frees a lot of space, and the queue has to wait meanwhile.</summary>
    public const int PhotoMinutes = 15;

    /// <summary>The phone at the counter that the player is looking around in, or null.</summary>
    public AppHelp? AppHelp => QuickFixJob?.AppHelp;

    /// <summary>Asks the customer if the phone is better now. Glasses can only be tried on, so those questions are free.</summary>
    /// <returns>What they say.</returns>
    public string AskAboutApps()
    {
        if (AppHelp is not { IsApproved: false } help)
            throw new InvalidOperationException("Nobody is waiting for help with their phone.");

        var answer = help.Ask();
        if (help.IsApproved)
            _workshop.RecordAppHelp(help.Problem);
        else if (help.Problem != AppProblem.HardToRead)
            QuickFixJob!.LowerPrice(Math.Max(LowestAppHelpPrice, QuickFixJob.Price - AppHelpDiscount));

        return answer;
    }

    /// <summary>Takes the USB adapter, and one stick for every customer.</summary>
    public bool CanMovePhotos =>
        AppHelp is { IsApproved: false, HasPhotos: true } && _workshop.Upgrades.Has(UpgradeType.UsbAdapter) && _workshop.Accessories.Has(Accessory.UsbStick);

    /// <summary>Moves the customer's photos to a USB stick. They pay for the stick and take it home.</summary>
    public AppResult MovePhotos()
    {
        if (!CanMovePhotos)
            throw new InvalidOperationException("There are no photos to move, or nothing to move them to.");

        var result = AppHelp!.MovePhotos();
        Report.RecordAccessorySold(_workshop.SellAccessory(Accessory.UsbStick));
        Advance(PhotoMinutes);
        return result;
    }

    // Everybody who gets a working phone back is happy, unless something else disappeared from it.
    private void RecordCounterCustomer(AppHelp? help)
    {
        if (help is { Damage: > 0 })
            _workshop.Reputation.RecordLostThings(help.Damage);
        else
            _workshop.Reputation.RecordHappyCustomer();
    }
}
