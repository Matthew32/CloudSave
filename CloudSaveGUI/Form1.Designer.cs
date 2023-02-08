
namespace CloudSaveGUI
{
    partial class Form1
    {
        /// <summary>
        /// Variable del diseñador necesaria.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Limpiar los recursos que se estén usando.
        /// </summary>
        /// <param name="disposing">true si los recursos administrados se deben desechar; false en caso contrario.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Código generado por el Diseñador de Windows Forms

        /// <summary>
        /// Método necesario para admitir el Diseñador. No se puede modificar
        /// el contenido de este método con el editor de código.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            this.dataGridView1 = new System.Windows.Forms.DataGridView();
            this.btnConfDeleteData = new System.Windows.Forms.Button();
            this.lblConfDelete = new System.Windows.Forms.Label();
            this.spinner = new System.Windows.Forms.PictureBox();
            this.btnLogOffDrive = new System.Windows.Forms.Button();
            this.btnDrive = new System.Windows.Forms.Button();
            this.btnBack = new System.Windows.Forms.Button();
            this.btnConf = new System.Windows.Forms.Button();
            this.btnList = new System.Windows.Forms.Button();
            this.btnEdit = new System.Windows.Forms.Button();
            this.btnAdd = new System.Windows.Forms.Button();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.panel1 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.spinner)).BeginInit();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // dataGridView1
            // 
            this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView1.Location = new System.Drawing.Point(16, 79);
            this.dataGridView1.Margin = new System.Windows.Forms.Padding(4);
            this.dataGridView1.Name = "dataGridView1";
            this.dataGridView1.RowHeadersWidth = 51;
            this.dataGridView1.Size = new System.Drawing.Size(747, 433);
            this.dataGridView1.TabIndex = 4;
            this.dataGridView1.Visible = false;
            // 
            // btnConfDeleteData
            // 
            this.btnConfDeleteData.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnConfDeleteData.Location = new System.Drawing.Point(476, 406);
            this.btnConfDeleteData.Margin = new System.Windows.Forms.Padding(4);
            this.btnConfDeleteData.Name = "btnConfDeleteData";
            this.btnConfDeleteData.Size = new System.Drawing.Size(99, 32);
            this.btnConfDeleteData.TabIndex = 6;
            this.btnConfDeleteData.Text = "Borrar";
            this.btnConfDeleteData.UseVisualStyleBackColor = true;
            this.btnConfDeleteData.Visible = false;
            this.btnConfDeleteData.Click += new System.EventHandler(this.btnConfDeleteData_Click);
            // 
            // lblConfDelete
            // 
            this.lblConfDelete.AutoSize = true;
            this.lblConfDelete.BackColor = System.Drawing.Color.Transparent;
            this.lblConfDelete.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblConfDelete.ForeColor = System.Drawing.Color.Black;
            this.lblConfDelete.Location = new System.Drawing.Point(135, 409);
            this.lblConfDelete.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblConfDelete.Name = "lblConfDelete";
            this.lblConfDelete.Size = new System.Drawing.Size(296, 25);
            this.lblConfDelete.TabIndex = 7;
            this.lblConfDelete.Text = "¿Borrar datos de base de datos?";
            this.lblConfDelete.Visible = false;
            // 
            // spinner
            // 
            this.spinner.BackColor = System.Drawing.Color.Transparent;
            this.spinner.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.spinner.Image = global::CloudSaveGUI.Properties.Resources.spinner_1;
            this.spinner.Location = new System.Drawing.Point(12, 79);
            this.spinner.Name = "spinner";
            this.spinner.Size = new System.Drawing.Size(751, 433);
            this.spinner.TabIndex = 10;
            this.spinner.TabStop = false;
            this.spinner.Visible = false;
            // 
            // btnLogOffDrive
            // 
            this.btnLogOffDrive.BackColor = System.Drawing.Color.Transparent;
            this.btnLogOffDrive.FlatAppearance.BorderSize = 0;
            this.btnLogOffDrive.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLogOffDrive.Image = global::CloudSaveGUI.Properties.Resources.APPDriveOn;
            this.btnLogOffDrive.Location = new System.Drawing.Point(700, 16);
            this.btnLogOffDrive.Margin = new System.Windows.Forms.Padding(4);
            this.btnLogOffDrive.Name = "btnLogOffDrive";
            this.btnLogOffDrive.Size = new System.Drawing.Size(64, 54);
            this.btnLogOffDrive.TabIndex = 9;
            this.btnLogOffDrive.UseVisualStyleBackColor = false;
            this.btnLogOffDrive.Visible = false;
            // 
            // btnDrive
            // 
            this.btnDrive.BackColor = System.Drawing.Color.Transparent;
            this.btnDrive.FlatAppearance.BorderSize = 0;
            this.btnDrive.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDrive.Image = global::CloudSaveGUI.Properties.Resources.APPDriveOff;
            this.btnDrive.Location = new System.Drawing.Point(699, 15);
            this.btnDrive.Margin = new System.Windows.Forms.Padding(4);
            this.btnDrive.Name = "btnDrive";
            this.btnDrive.Size = new System.Drawing.Size(64, 54);
            this.btnDrive.TabIndex = 8;
            this.btnDrive.UseVisualStyleBackColor = false;
            this.btnDrive.Visible = false;
            this.btnDrive.Click += new System.EventHandler(this.btnDrive_Click);
            // 
            // btnBack
            // 
            this.btnBack.AutoSize = true;
            this.btnBack.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
            this.btnBack.FlatAppearance.BorderSize = 0;
            this.btnBack.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnBack.Image = global::CloudSaveGUI.Properties.Resources.APPBack;
            this.btnBack.Location = new System.Drawing.Point(16, 15);
            this.btnBack.Margin = new System.Windows.Forms.Padding(4);
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(79, 55);
            this.btnBack.TabIndex = 5;
            this.btnBack.UseVisualStyleBackColor = true;
            this.btnBack.Visible = false;
            this.btnBack.Click += new System.EventHandler(this.btnBack_Click);
            // 
            // btnConf
            // 
            this.btnConf.BackColor = System.Drawing.Color.Transparent;
            this.btnConf.FlatAppearance.BorderSize = 0;
            this.btnConf.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnConf.ForeColor = System.Drawing.Color.CornflowerBlue;
            this.btnConf.Image = ((System.Drawing.Image)(resources.GetObject("btnConf.Image")));
            this.btnConf.Location = new System.Drawing.Point(415, 281);
            this.btnConf.Margin = new System.Windows.Forms.Padding(4);
            this.btnConf.Name = "btnConf";
            this.btnConf.Size = new System.Drawing.Size(197, 158);
            this.btnConf.TabIndex = 3;
            this.btnConf.UseVisualStyleBackColor = false;
            this.btnConf.Click += new System.EventHandler(this.btnConf_Click);
            // 
            // btnList
            // 
            this.btnList.BackColor = System.Drawing.Color.Transparent;
            this.btnList.FlatAppearance.BorderSize = 0;
            this.btnList.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnList.ForeColor = System.Drawing.Color.CornflowerBlue;
            this.btnList.Image = global::CloudSaveGUI.Properties.Resources.APPList;
            this.btnList.Location = new System.Drawing.Point(140, 281);
            this.btnList.Margin = new System.Windows.Forms.Padding(4);
            this.btnList.Name = "btnList";
            this.btnList.Size = new System.Drawing.Size(197, 158);
            this.btnList.TabIndex = 2;
            this.btnList.UseVisualStyleBackColor = false;
            this.btnList.Click += new System.EventHandler(this.btnList_Click);
            // 
            // btnEdit
            // 
            this.btnEdit.BackColor = System.Drawing.Color.Transparent;
            this.btnEdit.FlatAppearance.BorderSize = 0;
            this.btnEdit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEdit.ForeColor = System.Drawing.Color.CornflowerBlue;
            this.btnEdit.Image = global::CloudSaveGUI.Properties.Resources.APPEdit;
            this.btnEdit.Location = new System.Drawing.Point(415, 70);
            this.btnEdit.Margin = new System.Windows.Forms.Padding(4);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Size = new System.Drawing.Size(197, 158);
            this.btnEdit.TabIndex = 1;
            this.btnEdit.UseVisualStyleBackColor = false;
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);
            // 
            // btnAdd
            // 
            this.btnAdd.BackColor = System.Drawing.Color.Transparent;
            this.btnAdd.FlatAppearance.BorderSize = 0;
            this.btnAdd.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAdd.ForeColor = System.Drawing.Color.CornflowerBlue;
            this.btnAdd.Image = ((System.Drawing.Image)(resources.GetObject("btnAdd.Image")));
            this.btnAdd.Location = new System.Drawing.Point(140, 70);
            this.btnAdd.Margin = new System.Windows.Forms.Padding(4);
            this.btnAdd.Name = "btnAdd";
            this.btnAdd.Size = new System.Drawing.Size(197, 158);
            this.btnAdd.TabIndex = 0;
            this.btnAdd.UseVisualStyleBackColor = false;
            this.btnAdd.Click += new System.EventHandler(this.btnAdd_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.panel1);
            this.groupBox1.Location = new System.Drawing.Point(13, 73);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(750, 433);
            this.groupBox1.TabIndex = 11;
            this.groupBox1.TabStop = false;
            this.groupBox1.Visible = false;
            // 
            // panel1
            // 
            this.panel1.Location = new System.Drawing.Point(6, 21);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(738, 406);
            this.panel1.TabIndex = 0;
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(779, 518);
            this.Controls.Add(this.spinner);
            this.Controls.Add(this.btnLogOffDrive);
            this.Controls.Add(this.btnDrive);
            this.Controls.Add(this.lblConfDelete);
            this.Controls.Add(this.btnConfDeleteData);
            this.Controls.Add(this.btnBack);
            this.Controls.Add(this.dataGridView1);
            this.Controls.Add(this.btnConf);
            this.Controls.Add(this.btnList);
            this.Controls.Add(this.btnEdit);
            this.Controls.Add(this.btnAdd);
            this.Controls.Add(this.groupBox1);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "Form1";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "CloudSave";
            this.Load += new System.EventHandler(this.Form1_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.spinner)).EndInit();
            this.groupBox1.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnAdd;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Button btnList;
        private System.Windows.Forms.Button btnConf;
        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.Button btnBack;
        private System.Windows.Forms.Button btnConfDeleteData;
        private System.Windows.Forms.Label lblConfDelete;
        private System.Windows.Forms.Button btnDrive;
        private System.Windows.Forms.Button btnLogOffDrive;
        private System.Windows.Forms.PictureBox spinner;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Panel panel1;
    }
}

