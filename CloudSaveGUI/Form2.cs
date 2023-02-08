using CloudSaveGUI.GoogleDrive;
using CloudSaveGUI.Igdb;
using CloudSaveGUI.SQL;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CloudSaveGUI
{
    public partial class Form2 : Form
    {
        Jogo _jogo = new Jogo();
        public Form2()
        {
            InitializeComponent();
        }

        mainCloudSaveEntities db = new mainCloudSaveEntities();
        Drive drive = new Drive();
        DriveRepository repdr= new DriveRepository();

        private void btnPath_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog v1 = new FolderBrowserDialog();
            if (v1.ShowDialog() == DialogResult.OK)
            {
                txtBPath.Text = v1.SelectedPath;
            }
        }

        private void btnAddExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnPathSave_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog v1 = new FolderBrowserDialog();
            if (v1.ShowDialog() == DialogResult.OK)
            {
                txtBPathSave.Text = v1.SelectedPath;

            }
        }

        private DateTime Fecha()
        {
            DateTime fecha = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, DateTime.Now.Hour, DateTime.Now.Minute, DateTime.Now.Second,DateTimeKind.Local);
            return fecha;
        }

        private void btnAddAccept_Click(object sender, EventArgs e)
        {
            Videogame game = new Videogame();
            game.name = txtBName.Text;
            game.path = txtBPath.Text;
            game.pathSave = txtBPathSave.Text;
            game.created = Fecha();
            game.upload = false;
            if ((game.name.Equals(""))||(game.path.Equals(""))||(game.pathSave.Equals("")))
            {
                MessageBox.Show("Faltan campos por escribir", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            else
            {
                string folder=drive.CreateFolder(repdr.CloudSaveFolder(),game.name);
                repdr.NewFolderGame(folder, game.name);
                game.folder = repdr.LastId();
                db.Videogames.Add(game);
                db.SaveChanges();
                this.Hide();
                this.Close();
            }

        }

        private void Form2_Load(object sender, EventArgs e)
        {
        }

        internal void LoadText(Jogo j) 
        {
            txtBName.Text = j.Name;
            txtBPath.Text = j.Path;
            txtBPathSave.Text = j.PathSave;
            lblId.Text = j.Id.ToString();
            btnAddAccept.Hide();
            btnEdit.Show();
        }

        static readonly CancellationTokenSource s_cts = new CancellationTokenSource();

        private void btnEdit_Click(object sender, EventArgs e)
        {

            Videogame game = new Videogame();
            game.name = txtBName.Text;
            game.path = txtBPath.Text;
            game.pathSave = txtBPathSave.Text;
            game.updated = Fecha();

            long id = long.Parse(lblId.Text);

            Videogame vgame = db.Videogames.Where(f => f.id == id).ToList().First();
            GDrive gDrive = db.GDrives.Where(g => g.id == vgame.folder).ToList().First();

            Drive d = new Drive();

            d.RenameFolder(gDrive.folder, game.name);
            if (vgame == null) throw new Exception("");

            vgame.name = game.name;
            vgame.path=game.path;
            vgame.pathSave = game.pathSave;
            vgame.updated = Fecha();

            db.SaveChanges();

            //this.Hide();
            
            Form1 _f1 = new Form1();
            _f1.ErasePicture();
            try
            {
                _f1.ImagesAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
            finally
            {
                s_cts.Dispose();
            }
            
            Dispose();
        }
    }

}
