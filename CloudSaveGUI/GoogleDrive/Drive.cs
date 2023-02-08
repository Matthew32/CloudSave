using Google.Apis.Auth.OAuth2;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using static Google.Apis.Drive.v3.DriveService;

namespace CloudSaveGUI.GoogleDrive
{
    class Drive
    {
        private static DriveService GetService()
        {
            string[] scopes = new string[] { DriveService.Scope.Drive,
                               DriveService.Scope.DriveFile,};
            var clientId = "***ELIMINADA***";      // From https://console.developers.google.com  
            var clientSecret = "***ELIMINADA***";          // From https://console.developers.google.com  
            // here is where we Request the user to give us access, or use the Refresh Token that was previously stored in %AppData%  
            var credential = GoogleWebAuthorizationBroker.AuthorizeAsync(new ClientSecrets
            {
                ClientId = clientId,
                ClientSecret = clientSecret
            }, scopes,
            Environment.UserName, CancellationToken.None, new FileDataStore("MyAppsToken")).Result;
            //Once consent is recieved, your token will be stored locally on the AppData directory, so that next time you wont be prompted for consent.   

            DriveService service = new DriveService(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = "CloudSave",

            });
            service.HttpClient.Timeout = TimeSpan.FromMinutes(100);
            return service;
        }

        public string CreateFolder(string parent, string folderName)
        {
            var file = new Google.Apis.Drive.v3.Data.File();

            try
            {
                var service = GetService();
                var driveFolder = new Google.Apis.Drive.v3.Data.File();
                driveFolder.Name = folderName;
                driveFolder.MimeType = "application/vnd.google-apps.folder";
                driveFolder.Parents = new string[] { parent };
                var command = service.Files.Create(driveFolder);
                file = command.Execute();
            }
            catch (Exception e)
            {
                MessageBox.Show(e.ToString(), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return file.Id;
        }

        public void RenameFolder(string folder,string newName)
        {
            var service = GetService();
            Google.Apis.Drive.v3.Data.File body = new Google.Apis.Drive.v3.Data.File();
            body.Name = newName;

           var command= service.Files.Update(body, folder);
           var result=command.Execute();

        }

        public IEnumerable<Google.Apis.Drive.v3.Data.File> GetFolders(string folder)
        {
            var service = GetService();

            var fileList = service.Files.List();
            fileList.Q = $"mimeType='application/vnd.google-apps.folder' and '{folder}' in parents and trashed=false";
            fileList.Fields = "nextPageToken, files(id, name, size, mimeType)";

            var result = new List<Google.Apis.Drive.v3.Data.File>();

                string pageToken = null;
                do
                {
                    fileList.PageToken = pageToken;
                    var filesResult = fileList.Execute();
                    var files = filesResult.Files;
                    pageToken = filesResult.NextPageToken;
                    result.AddRange(files);
                } while ((pageToken != null)  );

            var folders = new List<Google.Apis.Drive.v3.Data.File>();

            foreach (Google.Apis.Drive.v3.Data.File file in result)
            {
                if(file.MimeType== "application/vnd.google-apps.folder")
                {
                    folders.Add(file);
                }
            }

            return folders;
        }

        public string UploadFile(Stream file, string fileName, string fileMime, string folder, string fileDescription)
        {
            DriveService service = GetService();


            var driveFile = new Google.Apis.Drive.v3.Data.File();
                    driveFile.Name = fileName;
                    driveFile.Description = fileDescription;
                    driveFile.MimeType = fileMime;
                    driveFile.Parents = new string[] { folder };


            var request = service.Files.Create(driveFile, file, fileMime);
                    request.Fields = "id";

                    var response = request.Upload();
                    if (response.Status != Google.Apis.Upload.UploadStatus.Completed)
                        throw response.Exception;

            return request.ResponseBody.Id;
        }

        public void DeleteFile(string fileId)
        {
            var service = GetService();
            var command = service.Files.Delete(fileId);
            var result = command.Execute();
        }

        public IEnumerable<Google.Apis.Drive.v3.Data.File> GetFiles(string folder)
        {
            var service = GetService();

            var fileList = service.Files.List();
            fileList.Q = $"mimeType!='application/vnd.google-apps.file' and '{folder}' in parents";
            fileList.Fields = "nextPageToken, files(id, name, size, mimeType)";

            var result = new List<Google.Apis.Drive.v3.Data.File>();

            try
            {               
                string pageToken = null;
                do
                {
                    fileList.PageToken = pageToken;
                    var filesResult = fileList.Execute();
                    var files = filesResult.Files;
                    pageToken = filesResult.NextPageToken;
                    result.AddRange(files);
                } while (pageToken != null);            
            }
            catch(Exception e)
            {
                MessageBox.Show(e.ToString(),"Error",MessageBoxButtons.OK,MessageBoxIcon.Error);
            }

            return result;

        }
    }
}
