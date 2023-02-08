
namespace CloudSaveGUI
{
    partial class Form2
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form2));
            this.lblName = new System.Windows.Forms.Label();
            this.txtBName = new System.Windows.Forms.TextBox();
            this.lblPath = new System.Windows.Forms.Label();
            this.folderBrowserDialog1 = new System.Windows.Forms.FolderBrowserDialog();
            this.txtBPath = new System.Windows.Forms.TextBox();
            this.btnPath = new System.Windows.Forms.Button();
            this.btnAddAccept = new System.Windows.Forms.Button();
            this.btnAddExit = new System.Windows.Forms.Button();
            this.btnPathSave = new System.Windows.Forms.Button();
            this.txtBPathSave = new System.Windows.Forms.TextBox();
            this.lblPathSave = new System.Windows.Forms.Label();
            this.btnEdit = new System.Windows.Forms.Button();
            this.lblId = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // lblName
            // 
            this.lblName.AutoSize = true;
            this.lblName.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblName.Location = new System.Drawing.Point(73, 47);
            this.lblName.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblName.Name = "lblName";
            this.lblName.Size = new System.Drawing.Size(69, 17);
            this.lblName.TabIndex = 0;
            this.lblName.Text = "Nombre:";
            // 
            // txtBName
            // 
            this.txtBName.Location = new System.Drawing.Point(147, 43);
            this.txtBName.Margin = new System.Windows.Forms.Padding(4);
            this.txtBName.Name = "txtBName";
            this.txtBName.Size = new System.Drawing.Size(503, 22);
            this.txtBName.TabIndex = 1;
            // 
            // lblPath
            // 
            this.lblPath.AutoSize = true;
            this.lblPath.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblPath.Location = new System.Drawing.Point(93, 78);
            this.lblPath.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblPath.Name = "lblPath";
            this.lblPath.Size = new System.Drawing.Size(47, 17);
            this.lblPath.TabIndex = 2;
            this.lblPath.Text = "Ruta:";
            // 
            // txtBPath
            // 
            this.txtBPath.Location = new System.Drawing.Point(147, 75);
            this.txtBPath.Margin = new System.Windows.Forms.Padding(4);
            this.txtBPath.Name = "txtBPath";
            this.txtBPath.Size = new System.Drawing.Size(503, 22);
            this.txtBPath.TabIndex = 3;
            // 
            // btnPath
            // 
            this.btnPath.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPath.Location = new System.Drawing.Point(659, 75);
            this.btnPath.Margin = new System.Windows.Forms.Padding(4);
            this.btnPath.Name = "btnPath";
            this.btnPath.Size = new System.Drawing.Size(47, 25);
            this.btnPath.TabIndex = 4;
            this.btnPath.Text = "...";
            this.btnPath.UseVisualStyleBackColor = true;
            this.btnPath.Click += new System.EventHandler(this.btnPath_Click);
            // 
            // btnAddAccept
            // 
            this.btnAddAccept.Location = new System.Drawing.Point(527, 165);
            this.btnAddAccept.Margin = new System.Windows.Forms.Padding(4);
            this.btnAddAccept.Name = "btnAddAccept";
            this.btnAddAccept.Size = new System.Drawing.Size(100, 28);
            this.btnAddAccept.TabIndex = 5;
            this.btnAddAccept.Text = "Aceptar";
            this.btnAddAccept.UseVisualStyleBackColor = true;
            this.btnAddAccept.Click += new System.EventHandler(this.btnAddAccept_Click);
            // 
            // btnAddExit
            // 
            this.btnAddExit.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnAddExit.Location = new System.Drawing.Point(635, 165);
            this.btnAddExit.Margin = new System.Windows.Forms.Padding(4);
            this.btnAddExit.Name = "btnAddExit";
            this.btnAddExit.Size = new System.Drawing.Size(100, 28);
            this.btnAddExit.TabIndex = 6;
            this.btnAddExit.Text = "Cancelar";
            this.btnAddExit.UseVisualStyleBackColor = true;
            this.btnAddExit.Click += new System.EventHandler(this.btnAddExit_Click);
            // 
            // btnPathSave
            // 
            this.btnPathSave.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPathSave.Location = new System.Drawing.Point(659, 108);
            this.btnPathSave.Margin = new System.Windows.Forms.Padding(4);
            this.btnPathSave.Name = "btnPathSave";
            this.btnPathSave.Size = new System.Drawing.Size(47, 25);
            this.btnPathSave.TabIndex = 9;
            this.btnPathSave.Text = "...";
            this.btnPathSave.UseVisualStyleBackColor = true;
            this.btnPathSave.Click += new System.EventHandler(this.btnPathSave_Click);
            // 
            // txtBPathSave
            // 
            this.txtBPathSave.Location = new System.Drawing.Point(147, 108);
            this.txtBPathSave.Margin = new System.Windows.Forms.Padding(4);
            this.txtBPathSave.Name = "txtBPathSave";
            this.txtBPathSave.Size = new System.Drawing.Size(503, 22);
            this.txtBPathSave.TabIndex = 8;
            // 
            // lblPathSave
            // 
            this.lblPathSave.AutoSize = true;
            this.lblPathSave.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblPathSave.Location = new System.Drawing.Point(12, 111);
            this.lblPathSave.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblPathSave.Name = "lblPathSave";
            this.lblPathSave.Size = new System.Drawing.Size(125, 17);
            this.lblPathSave.TabIndex = 7;
            this.lblPathSave.Text = "Ruta savegame:";
            // 
            // btnEdit
            // 
            this.btnEdit.Location = new System.Drawing.Point(527, 165);
            this.btnEdit.Margin = new System.Windows.Forms.Padding(4);
            this.btnEdit.Name = "btnEdit";
            this.btnEdit.Size = new System.Drawing.Size(100, 28);
            this.btnEdit.TabIndex = 10;
            this.btnEdit.Text = "Actualizar";
            this.btnEdit.UseVisualStyleBackColor = true;
            this.btnEdit.Visible = false;
            this.btnEdit.Click += new System.EventHandler(this.btnEdit_Click);
            // 
            // lblId
            // 
            this.lblId.AutoSize = true;
            this.lblId.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblId.Location = new System.Drawing.Point(17, 176);
            this.lblId.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblId.Name = "lblId";
            this.lblId.Size = new System.Drawing.Size(21, 17);
            this.lblId.TabIndex = 11;
            this.lblId.Text = "id";
            this.lblId.Visible = false;
            // 
            // Form2
            // 
            this.AcceptButton = this.btnAddAccept;
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.btnAddExit;
            this.ClientSize = new System.Drawing.Size(779, 208);
            this.Controls.Add(this.lblId);
            this.Controls.Add(this.btnEdit);
            this.Controls.Add(this.btnPathSave);
            this.Controls.Add(this.txtBPathSave);
            this.Controls.Add(this.lblPathSave);
            this.Controls.Add(this.btnAddExit);
            this.Controls.Add(this.btnAddAccept);
            this.Controls.Add(this.btnPath);
            this.Controls.Add(this.txtBPath);
            this.Controls.Add(this.lblPath);
            this.Controls.Add(this.txtBName);
            this.Controls.Add(this.lblName);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "Form2";
            this.Text = "CloudSave [Añadir]";
            this.Load += new System.EventHandler(this.Form2_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblName;
        private System.Windows.Forms.TextBox txtBName;
        private System.Windows.Forms.Label lblPath;
        private System.Windows.Forms.FolderBrowserDialog folderBrowserDialog1;
        private System.Windows.Forms.TextBox txtBPath;
        private System.Windows.Forms.Button btnPath;
        private System.Windows.Forms.Button btnAddAccept;
        private System.Windows.Forms.Button btnAddExit;
        private System.Windows.Forms.Button btnPathSave;
        private System.Windows.Forms.TextBox txtBPathSave;
        private System.Windows.Forms.Label lblPathSave;
        private System.Windows.Forms.Button btnEdit;
        private System.Windows.Forms.Label lblId;
    }
}