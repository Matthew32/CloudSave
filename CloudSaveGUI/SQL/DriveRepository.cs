using CloudSaveGUI.GoogleDrive;
using System;

using System.Linq;
using System.Windows;

namespace CloudSaveGUI.SQL
{
    class DriveRepository
    {
        mainCloudSaveEntities db = new mainCloudSaveEntities();
        
        private void refreshData()
        {
            
        }

        public string CloudSaveFolder()
        {
            string s = "";

            var data = from drive in db.GDrives
                       select drive;

            foreach (GDrive d in data.ToList())
            {                
                if (d.Name.Equals("CloudSave"))
                {
                    s=d.folder;
                }
            }

            return s;
        }

        public Boolean ExistCloudSave()
        {
            Boolean i = false;

            Drive d = new Drive();

            var data = from drive in db.GDrives
                       select drive;
            try
            {
                foreach (Google.Apis.Drive.v3.Data.File f in d.GetFolders("root"))
                {
                    if (f.Name.Equals("CloudSave"))
                    {
                        foreach (GDrive dr in data.ToList())
                        {
                            if (dr.folder == f.Id.ToString())
                            {
                                i = true;
                            }
                        }
                    }
                    //MessageBox.Show(b + ". "+f.Name+":" + i);
                }
            }
            catch
            {

            }
            

            return i;
        }

        public long LastId() 
        {
            long l = 0;
            var data = from drive in db.GDrives
                       select drive;

            int i = 1;

            foreach (GDrive dr in data.ToList())
            {
                if (i == data.Count())
                {
                    l = dr.id;
                }
                i++;
            }

            return l;
        }

        public void NewFolderGame(string idFolder,string folderName)
        {
            GDrive gd = new GDrive();
            gd.Name = folderName;
            gd.folder = idFolder;
            gd.id = LastId()+1;
            gd.ParentId = 1;
            db.GDrives.Add(gd);
            db.SaveChanges();
        }
        
    }
}
