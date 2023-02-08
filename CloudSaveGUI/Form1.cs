using CloudSaveGUI.Igdb;
using CloudSaveGUI.SQL;
using Google.Apis.Drive.v3.Data;
using IGDB;
using IGDB.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Drive = CloudSaveGUI.GoogleDrive.Drive;

namespace CloudSaveGUI
{
    public partial class Form1 : Form
    {
        mainCloudSaveEntities db = new mainCloudSaveEntities();
        DriveRepository dr = new DriveRepository();
        Jogo _jogo = new Jogo();
        public Form1()
        {
            InitializeComponent();
        }

        private DateTime Fecha()
        {
            DateTime fecha = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, DateTime.Now.Hour, DateTime.Now.Minute, DateTime.Now.Second, DateTimeKind.Local);
            return fecha;
        }

        private void hide_buttons_main()
        {
            btnAdd.Hide();
            btnConf.Hide();
            btnEdit.Hide();
            btnList.Hide();
            btnConfDeleteData.Hide();
            lblConfDelete.Hide();
            dataGridView1.Show();
            btnBack.Show();
            btnLogOffDrive.Hide();
            
        }

        private void hide_edit()
        {
            btnAdd.Hide();
            btnConf.Hide();
            btnEdit.Hide();
            btnList.Hide();
            dataGridView1.Hide();
            btnBack.Show();
            btnConfDeleteData.Hide();
            lblConfDelete.Hide();
            groupBox1.Show();
            panel1.Show();
            Icons_drive(dr.ExistCloudSave());
        }

        private void show_buttons_main()
        {
            btnAdd.Show();
            btnConf.Show();
            btnEdit.Show();
            btnList.Show();
            dataGridView1.Hide();
            btnBack.Hide();
            btnConfDeleteData.Hide();
            lblConfDelete.Hide();
            groupBox1.Hide();
            panel1.Hide();
            Icons_drive(dr.ExistCloudSave());
        } 
        
        private void hide_all_conf()
        {
            btnAdd.Hide();
            btnConf.Hide();
            btnEdit.Hide();
            btnList.Hide();
            dataGridView1.Hide();
            btnBack.Show();
            btnConfDeleteData.Show();
            lblConfDelete.Show();
        }

        private void Icons_drive(Boolean display)
        {

            if (display)
            {
                btnLogOffDrive.Show();
                btnDrive.Hide();
            }
            else
            {
                btnDrive.Show();
                btnLogOffDrive.Hide();
            }
        }

        
        private void btnAdd_Click(object sender, EventArgs e)
        {
            Form2 f2 = new Form2();
            f2.Text= "CloudSave [Añadir]";
            f2.ShowDialog();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
 
            var data = from g in db.Videogames
                       select new
                       {
                           ID = g.id,
                           Name = g.name,
                           Path = g.path,
                           PathSave = g.pathSave,
                           Created = g.created,
                           Updated = g.updated,
                           UploadDate = g.uploadDate,
                           Upload = g.upload
                       };

            if (data.Count() > 0)
            {
                dataGridView1.DataSource = data.ToList();
            }
            else
            {
                MessageBox.Show("Bienvenido a CloudSave", "CloudSave",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
            }

            Icons_drive(dr.ExistCloudSave());
            ErasePicture();
        }

        

        private void btnList_Click(object sender, EventArgs e)
        {
            hide_buttons_main();
            var data = from g in db.Videogames
                       select new
                       {
                           ID = g.id,
                           Name = g.name,
                           Path = g.path,
                           PathSave = g.pathSave,
                           Created = g.created,
                           Updated = g.updated,
                           UploadDate = g.uploadDate,
                           Upload = g.upload
                       };
            if (data.Count() > 0)
            {
                dataGridView1.DataSource = data.ToList();
            }
            else
            {
                dataGridView1.DataSource = data.ToList();
                MessageBox.Show("No hay datos", "Nothing", MessageBoxButtons.OK, MessageBoxIcon.Information);
                show_buttons_main();
            }
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            if (groupBox1.Controls.ContainsKey("pictureBox1")) { ErasePicture(); }
            show_buttons_main();
        }

        private void btnConf_Click(object sender, EventArgs e)
        {
            hide_all_conf();
           
        }

        private void btnConfDeleteData_Click(object sender, EventArgs e)
        {
            
            var result = MessageBox.Show("¿Estas seguro de borrar los datos?", "Ultima oportunidad", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {

                result= MessageBox.Show("¿Quiere borrar los datos guardados de CloudSave?", "¿Seguro?", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if(result==DialogResult.Yes)
                {
                    Drive d = new Drive();
                    d.DeleteFile(dr.CloudSaveFolder());
                    
                }

                // cancel the closure of the form.
                db.Database.ExecuteSqlCommand("Delete from Videogames");
                db.Database.ExecuteSqlCommand("Delete from GDrive where Name!='root'");
                db.SaveChanges();

                MessageBox.Show("Se va a reiniciar la aplicacion");
                Application.Restart();
                
            }
            Icons_drive(dr.ExistCloudSave());
        }

        private void PictureBox_Click(object sender, EventArgs e)
        {
            
            Form2 _f2 = new Form2();
            Control c = (Control)sender;
            var data1 = db.Videogames.Where(g=>g.name==c.Text);
            Videogame v = data1.ToList().First();
            _jogo.Name = v.name;
            _jogo.Path = v.path;
            _jogo.PathSave = v.pathSave;
            _jogo.Id = v.id;
            _f2.LoadText(_jogo);
            _f2.Text = "CloudSave [Modificar]";
            _f2.ShowDialog();
        }

        private async void btnEdit_ClickAsync(object sender, EventArgs e)
        {


            try
            {
                hide_edit();
                spinner.SizeMode = PictureBoxSizeMode.CenterImage;
                spinner.Show();
                await ErasePicture();
                await ImagesAsync();
                spinner.Hide();
            }
            catch (Exception exp)
            {
                MessageBox.Show(exp.ToString());
            }
        }

        private void btnDrive_Click(object sender, EventArgs e)
        {
            if (dr.CloudSaveFolder() == "")
            {
                try
                {
                    Drive d = new Drive();
                    GDrive gDrive = new GDrive();
                    gDrive.id =(long) dr.LastId()+1;
                    gDrive.Name = "CloudSave";
                    gDrive.folder = d.CreateFolder("root", gDrive.Name);
                    gDrive.ParentId = 0;
                    db.GDrives.Add(gDrive);
                    db.SaveChanges();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.ToString());
                }  
            }
            Icons_drive(dr.ExistCloudSave());
        }

        public async Task ErasePicture()
        {
            int i = 1;
            int index = panel1.Controls.IndexOfKey("pictureBox" + i);
            if(index != -1)
            {
                PictureBox pb = (PictureBox) panel1.Controls[index];
                pb.Click -= this.PictureBox_Click;
                do
                {
                    string s = "pictureBox" + i;
                    panel1.Controls.RemoveByKey(s);
                    i++;
                } while (panel1.Controls.ContainsKey("pictureBox" + i));
            }
            //MessageBox.Show("Imagenes borradas");
                
        }
        int TJuegos = 0;
        
        public async Task ImagesAsync()
        {

            var data = from g in db.Videogames
                       select g;
            
            //MessageBox.Show(v3.name);
            if (data.Any())
            {
                    
                
                Api api = new Api();
                var igdb = api.getService();
                int i = 1;
                int x = 25;
                int y = 1;
                Control pictureBox = null;

                foreach (Videogame v in data.ToList())
                {
                    Jogo j = new Jogo();
                    j.Id = v.id;
                    j.Name = v.name;
                    j.Path = v.path;
                    j.PathSave = v.pathSave;
                    var games = await igdb.QueryAsync<Game>(IGDBClient.Endpoints.Games, query: $"search \"{j.Name}\"; fields artworks.image_id,id,name,cover.*;");
                    var game = games.First();
                    j.Caratula = "https:" + game.Cover.Value.Url;
                    //Console.WriteLine(j.Caratula);
                    _jogo = j;
                    panel1.Controls.Add(new PictureBox
                    {
                        Name = "pictureBox" + i,
                        Text = j.Name,
                        Size = new Size(16, 16),
                        SizeMode = PictureBoxSizeMode.AutoSize,
                        Location = new Point(x, y),
                        ImageLocation = j.Caratula,
                        Cursor = Cursors.Hand,

                    });

                    int index = panel1.Controls.IndexOfKey("pictureBox" + i);

                    pictureBox = panel1.Controls[index];
                    pictureBox.Click += this.PictureBox_Click;
                    x = x + 100;
                    if (i % 5 == 0) { y = y + 100; x = 25; }
                    i++;
                    j = new Jogo();

                }
                TJuegos = i;
                pictureBox = null;
                panel1.AutoScroll = true;
                data = null;
            }
            else
            {
                MessageBox.Show("No hay datos", "Nothing", MessageBoxButtons.OK, MessageBoxIcon.Information);
                show_buttons_main();
            }
               
        }

        private async void restartApp_Click(object sender, EventArgs e)
        {
            //await ErasePicture();
            var data = from v in db.Videogames
                       select v;

            //MessageBox.Show(v3.name);
            if (data.Any())
            {

                
                Api api = new Api();
                var igdb = api.getService();
                int i = 1;
                int x = 25;
                int y = 1;
                Control pictureBox = null;

                foreach (Videogame v in data.ToList())
                {
                    Jogo j = new Jogo();
                    j.Id = v.id;
                    j.Name = v.name;
                    j.Path = v.path;
                    j.PathSave = v.pathSave;
                    var games = await igdb.QueryAsync<Game>(IGDBClient.Endpoints.Games, query: $"search \"{j.Name}\"; fields artworks.image_id,id,name,cover.*;");
                    //MessageBox.Show(j.Name);
                    var game = games.First();
                    j.Caratula = "https:" + game.Cover.Value.Url;
                    //Console.WriteLine(j.Caratula);
                    _jogo = j;
                    panel1.Controls.Add(new PictureBox
                    {
                        Name = "pictureBox" + i,
                        Text = j.Name,
                        Size = new Size(16, 16),
                        SizeMode = PictureBoxSizeMode.AutoSize,
                        Location = new Point(x, y),
                        ImageLocation = j.Caratula,
                        Cursor = Cursors.Hand,

                    });

                    int index = panel1.Controls.IndexOfKey("pictureBox" + i);

                    pictureBox = panel1.Controls[index];
                    pictureBox.Click += this.PictureBox_Click;
                    x = x + 100;
                    if (i % 5 == 0) { y = y + 100; x = 25; }
                    i++;
                    j = new Jogo();
                    games = null;

                }
                TJuegos = i;
                pictureBox = null;
                panel1.AutoScroll = true;
                data = null;

            }
            else
            {
                MessageBox.Show("No hay datos", "Nothing", MessageBoxButtons.OK, MessageBoxIcon.Information);
                show_buttons_main();
            }

        }
    }
}
