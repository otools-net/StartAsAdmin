using Otools.Net.StartAsAdmin.Infrastructure.Folders;
using Otools.Net.StartAsAdmin.Infrastructure.Security;

namespace Otools.Net.StartAsAdmin.Infrastructure.Tests.Folders;

public sealed class UserProfilePathsTests
{
    [Fact]
    public void ExpandForProfile_UsesTheOtherUsersProfile()
    {
        var expanded = UserProfilePaths.ExpandForProfile(@"%USERPROFILE%\AppData\Roaming\Startup", @"C:\Users\jane");

        Assert.Equal(@"C:\Users\jane\AppData\Roaming\Startup", expanded);
    }

    [Fact]
    public void ExpandForProfile_MapsAppDataToTheOtherUser()
    {
        var expanded = UserProfilePaths.ExpandForProfile(@"%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup", @"C:\Users\jane");

        Assert.Equal(@"C:\Users\jane\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup", expanded);
    }

    [Fact]
    public void GetStartupFolder_ForCurrentUser_MatchesShellFolder()
    {
        var sid = CurrentProcessSecurity.CurrentUserSid();

        var folder = UserProfilePaths.GetStartupFolder(sid);

        Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.Startup), folder, ignoreCase: true);
    }

    [Fact]
    public void GetProfilePath_ForCurrentUser_MatchesUserProfile() =>
        Assert.Equal(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            UserProfilePaths.GetProfilePath(CurrentProcessSecurity.CurrentUserSid()),
            ignoreCase: true);
}
