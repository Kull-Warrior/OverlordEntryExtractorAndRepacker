using Microsoft.Win32;
using System.IO;
using System.Windows;

namespace OverlordEntryExtractorAndRepacker
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Browse_File_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "PRP Files (*.prp)|*.prp|" +
                        "PSP Files (*.psp)|*.psp|" +
                        "PVP Files (*.pvp)|*.pvp|" +
                        "All Project Files|*.prp;*.psp;*.pvp";
            if (openFileDialog.ShowDialog() == true)
                resourceFilePath.Text = openFileDialog.FileName;
        }

        private void Extract_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(resourceFilePath.Text) || !File.Exists(resourceFilePath.Text))
            {
                MessageBox.Show("Please select a valid resource file.");
                return;
            }
            RefTableTool.ExplodeFile(resourceFilePath.Text);

            MessageBox.Show("Extraction successful.");
        }

        private void Browse_Directory_Click(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog folderDialog = new OpenFolderDialog();

            if (folderDialog.ShowDialog() == true)
            {
                resourceDirectoryPath.Text = folderDialog.FolderName;
            }
        }

        private void Repack_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(resourceDirectoryPath.Text) || !Directory.Exists(resourceDirectoryPath.Text))
                {
                    MessageBox.Show("Please select a valid resource directory.");
                    return;
                }
                RefTableTool.Rebuild(resourceDirectoryPath.Text);

                MessageBox.Show("Rebuild successful.");
            }
            catch(Exception ex)
            {
                throw new Exception("An error occurred during repackaging: " + ex.Message);
            }
        }
    }
}