using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Drive.v3.Data;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using Microsoft.Win32;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Threading.Tasks;
using System.Diagnostics;

using System.Configuration;
using Microsoft.Extensions.Configuration;

namespace RacetrimLiveryTool
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    /// 

    internal class DriveAPI
    {
        // Download function
        public async Task DownloadLivery(string ACCdir, TextBlock status)
        {
            UserCredential cred;
            string client_id = "168338213886-1udorabbjrrsn4bf2r0h3f4l0t63gqlk.apps.googleusercontent.com";

            ClientSecrets secrets = new ClientSecrets();
            secrets.ClientId = client_id;

            // with file. uncomment GoogleClientSecrets if string doesn't work
            cred = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                secrets,
                new[] { DriveService.Scope.Drive },
                "user", CancellationToken.None, new FileDataStore("Drive.TestDataStore"));

            var userservice = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = cred,
                ApplicationName = "Racetrim Livery Tool"
            });

            var folderreq = userservice.Files.List();
            folderreq.SupportsAllDrives = true;
            folderreq.IncludeItemsFromAllDrives = true;
            folderreq.Q = "'18ERuvPbXp3x6i8LL1WHCUkh5T3dSgvLz' in parents and trashed = false";

            var testfolder = folderreq.Execute();

            System.Windows.MessageBox.Show("Description of my file: " + testfolder.Files.Count().ToString());

            foreach (var folder in testfolder.Files)
            {
                Debug.WriteLine(folder.Name + " : " + folder.Id);
                status.Text = "Downloading " + folder.Name + "...";

                DirectoryInfo irlfolder = Directory.CreateDirectory(ACCdir + "\\" + folder.Name);

                // reuse the request from earlier, but use the ID of the livery folder
                folderreq.SupportsAllDrives = true;
                folderreq.IncludeItemsFromAllDrives = true;
                folderreq.Q = "'" + folder.Id + "' in parents and trashed = false";

                var liveryfolder = folderreq.Execute();

                foreach(var file in liveryfolder.Files)
                {
                    // use memory stream to download file
                    var fileget = userservice.Files.Get(file.Id);
                    var stream = new MemoryStream();

                    fileget.Download(stream);

                    stream.Position = 0;

                    FileStream newfile = new FileStream(irlfolder.FullName + "\\" + file.Name, FileMode.Create, FileAccess.Write);
                    stream.CopyTo(newfile);
                }

            }
        }

        // Upload function
        public async Task UploadLivery(string livery, string liverypath, string[] contents)
        {
            UserCredential cred;
            string client_id = "168338213886-1udorabbjrrsn4bf2r0h3f4l0t63gqlk.apps.googleusercontent.com";

            ClientSecrets secrets = new ClientSecrets();
            secrets.ClientId = client_id;

            // with file. uncomment GoogleClientSecrets if string doesn't work
            cred = await GoogleWebAuthorizationBroker.AuthorizeAsync(
                secrets,
                new[] { DriveService.Scope.Drive },
                "user", CancellationToken.None, new FileDataStore("Drive.TestDataStore"));

            var userservice = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = cred,
                ApplicationName = "Racetrim Livery Tool"
            });

            var folderreq = userservice.Files.List();
            folderreq.SupportsAllDrives = true;
            folderreq.IncludeItemsFromAllDrives = true;
            folderreq.Q = "'18ERuvPbXp3x6i8LL1WHCUkh5T3dSgvLz' in parents and trashed = false and name = '" + livery + "'";
            Debug.WriteLine("'18ERuvPbXp3x6i8LL1WHCUkh5T3dSgvLz' in parents and trashed = false and name = '" + livery + "'");

            var testfolder = folderreq.Execute();
            Google.Apis.Drive.v3.Data.File newfolder;

            // if the folder already exists:
            if (testfolder.Files.Count() > 0){
                newfolder = testfolder.Files.First();
                Debug.WriteLine("Found livery " + newfolder.Name);
            }
            else
            // if the folder doesn't exist:
            {
                Debug.WriteLine("Did not find livery " + livery);

                // first, specify what we want to create
                var filedata = new Google.Apis.Drive.v3.Data.File()
                {
                    Name = livery,
                    MimeType = "application/vnd.google-apps.folder",
                    Parents = new List<string>
                    {
                        "18ERuvPbXp3x6i8LL1WHCUkh5T3dSgvLz"
                    }
                };

                // next, create the folder in Google Drive
                var createfolder = userservice.Files.Create(filedata);
                createfolder.SupportsAllDrives = true;
                createfolder.Fields = "id";
                newfolder = createfolder.Execute();
                Debug.WriteLine("Folder ID: " + newfolder.Id);
            }

            folderreq.Q = "'" + newfolder.Id + "' in parents and trashed = false and name = '" + livery + "'";

            // make a list of everything in the livery folder
            var liveryfolder = folderreq.Execute();

            // if folder with files, update files
            if (liveryfolder.Files.Count() > 0)
            {
                
                foreach (var filepath in contents)
                {
                    var file = new FileStream(filepath, FileMode.Open, FileAccess.Read);

                    var files = filepath.Split('\\');
                    var filename = files.Last();

                    string filetype = "";

                    if (filename.EndsWith("json")) filetype = "application/json";
                    else if (filename.EndsWith(".png")) filetype = "image/png";
                    else if (filename.EndsWith("_1.dds")) filetype = "image/dds";
                    else continue;

                        // first, specify what we want to create
                    var filedata = new Google.Apis.Drive.v3.Data.File()
                    {
                        Name = filename,
                        Parents = new List<string>
                    {
                        newfolder.Id
                    }
                    };

                    foreach (var googlefile in liveryfolder.Files)
                    {
                        // next, find the correct file & update the file in Google Drive
                        if (googlefile.Name == filename)
                        {
                            var createfile = userservice.Files.Update(filedata, googlefile.Id, file, filetype);
                            createfile.SupportsAllDrives = true;
                            createfile.Fields = "id";
                            var newfile = createfile.Upload();
                            Debug.WriteLine("Updated file");
                        }
                    }
                }
                
            }
            // if folder has no files, create files
            else
            {
                foreach (var filepath in contents)
                {
                    var file = new FileStream(filepath, FileMode.Open, FileAccess.Read);

                    var files = filepath.Split('\\');
                    var filename = files.Last();

                    string filetype = "";

                    if (filename.EndsWith("json")) filetype = "application/json";
                    else if (filename.EndsWith(".png")) filetype = "image/dds";
                    else if (filename.EndsWith("_1.dds")) filetype = "image/dds";
                    else continue;

                        // first, specify what we want to create
                    var filedata = new Google.Apis.Drive.v3.Data.File()
                    {
                        Name = filename,
                        Parents = new List<string>
                    {
                        newfolder.Id
                    }
                    };

                    // next, create the file in Google Drive
                    var createfile = userservice.Files.Create(filedata, file, filetype);
                    createfile.SupportsAllDrives = true;
                    createfile.Fields = "id";
                    var newfile = createfile.Upload();
                    Debug.WriteLine("File name: " + filename);
                }
            }
            
        }
    }

    public partial class MainWindow : Window
    {
        OpenFolderDialog liveryfolder = new OpenFolderDialog();
        DriveAPI driveAPI = new DriveAPI();

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void Upload_Click(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog livery = new OpenFolderDialog();

            if (liveryfolder.FolderName.EndsWith("Assetto Corsa Competizione\\Customs\\Liveries") == true)
            {
                if (livery.ShowDialog() == true)
                {
                    System.Windows.MessageBox.Show("Selected " + livery.SafeFolderName + " for upload.");
                    var livcontents = Directory.GetFiles(livery.FolderName);
                    Debug.WriteLine(livcontents[0]);
                    await driveAPI.UploadLivery(livery.SafeFolderName, livery.FolderName, livcontents);
                }
            }
            else
            {
                System.Windows.MessageBox.Show(@"Error: Liveries folder not found. Please find your ""Assetto Corsa Competizione"" folder (in Documents by default) and set the directory to Assetto Corsa Competizione\Customs\Liveries.");
            }
        }

        private async void Download_Click(object sender, RoutedEventArgs e)
        {
            if (liveryfolder.FolderName.EndsWith("Assetto Corsa Competizione\\Customs\\Liveries") == true)
            {
                Status.Text = "Downloading, please do not close this window...";
                await driveAPI.DownloadLivery(liveryfolder.InitialDirectory, Status);
                Status.Text = "Download complete!";
            }
            else
            {
                System.Windows.MessageBox.Show(@"Error: Liveries folder not found. Please find your ""Assetto Corsa Competizione"" folder (in Documents by default) and set the directory to Assetto Corsa Competizione\Customs\Liveries.");
            }
        }

        private void ToggleStartup(object sender, RoutedEventArgs e)
        {
            RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            // Use System.Reflection.Assembly.GetExecutingAssembly().Location to get the path of your executable
            string appPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            key.SetValue("RacetrimLiveryTool", appPath);
            System.Windows.MessageBox.Show("done");
            
        }

        private void UntoggleStartup(object sender, RoutedEventArgs e)
        {
            RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            // Use System.Reflection.Assembly.GetExecutingAssembly().Location to get the path of your executable
            string appPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            key.DeleteValue("RacetrimLiveryTool", true);
        }

        private void SetFolderPath(object sender, RoutedEventArgs e)
        {
            if (liveryfolder.ShowDialog() == true)
            {
                System.Windows.MessageBox.Show("Selected " + liveryfolder.FolderName + " as the directory.");
                liveryfolder.InitialDirectory = liveryfolder.FolderName;
            }
        }
    }
}