namespace CloudSaveGUI.Igdb
{
    class Jogo
    {
        private long _id;
        private string name;
        private string path;
        private string pathSave;
        private string caratula;

        public Jogo()
        {
        }

        public Jogo(long id, string name, string path, string pathSave, string caratula)
        {
            _id = id;
            this.name = name;
            this.path = path;
            this.pathSave = pathSave;
            this.caratula = caratula;
        }

        public string Name { get => name; set => name = value; }
        public string Path { get => path; set => path = value; }
        public string PathSave { get => pathSave; set => pathSave = value; }
        public string Caratula { get => caratula; set => caratula = value; }
        public long Id { get => _id; set => _id = value; }
    }
}
