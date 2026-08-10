// Copyright (c) Voland007 2026. All rights reserved.
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MMMapEditor
{
    internal sealed class PngExportForm : Form
    {
        private const int DefaultGridColumnCount = 5;
        private const int DefaultGridRowCount = 4;

        private readonly string mapsDirectory;
        private readonly Size mapPixelSize;
        private readonly Func<
            IReadOnlyList<MapPngPlacement>,
            string,
            Action<int, int, string>,
            Size> exportMaps;

        private readonly DataGridView mapsGrid;
        private readonly DataGridViewTextBoxColumn fileColumn;
        private readonly DataGridViewTextBoxColumn columnColumn;
        private readonly DataGridViewTextBoxColumn rowColumn;
        private readonly DataGridViewButtonColumn browseColumn;
        private readonly TextBox outputPathTextBox;
        private readonly Label summaryLabel;
        private readonly Label statusLabel;
        private readonly Button addMapsButton;
        private readonly Button removeMapsButton;
        private readonly Button resetButton;
        private readonly Button outputBrowseButton;
        private readonly Button exportButton;
        private readonly Button cancelButton;
        private bool isExporting;

        public PngExportForm(
            string mapsDirectory,
            Size mapPixelSize,
            Func<
                IReadOnlyList<MapPngPlacement>,
                string,
                Action<int, int, string>,
                Size> exportMaps)
        {
            this.mapsDirectory = Path.GetFullPath(
                string.IsNullOrWhiteSpace(mapsDirectory)
                    ? AppDomain.CurrentDomain.BaseDirectory
                    : mapsDirectory);
            this.mapPixelSize = mapPixelSize;
            this.exportMaps = exportMaps ?? throw new ArgumentNullException(nameof(exportMaps));

            Text = "Экспорт карт в PNG";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new Size(820, 540);
            ClientSize = new Size(1040, 680);
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                ColumnCount = 1,
                RowCount = 6
            };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var instructionsLabel = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(990, 0),
                Margin = new Padding(0, 0, 0, 8),
                Text = "Выберите карты и задайте их положение в общей сетке. " +
                       "Столбцы и строки нумеруются с 1; строка 1 находится сверху."
            };

            mapsGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                BackgroundColor = SystemColors.Window,
                BorderStyle = BorderStyle.Fixed3D,
                MultiSelect = true,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2,
                Margin = new Padding(0, 0, 0, 8)
            };

            fileColumn = new DataGridViewTextBoxColumn
            {
                Name = "MapFile",
                HeaderText = "Файл карты (.map)",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 340,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            columnColumn = new DataGridViewTextBoxColumn
            {
                Name = "GridColumn",
                HeaderText = "Столбец",
                Width = 78,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            rowColumn = new DataGridViewTextBoxColumn
            {
                Name = "GridRow",
                HeaderText = "Строка",
                Width = 72,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            browseColumn = new DataGridViewButtonColumn
            {
                Name = "Browse",
                HeaderText = "",
                Text = "Обзор...",
                UseColumnTextForButtonValue = true,
                Width = 92,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            mapsGrid.Columns.AddRange(fileColumn, columnColumn, rowColumn, browseColumn);
            mapsGrid.CellContentClick += MapsGrid_CellContentClick;
            mapsGrid.CellEndEdit += MapsGrid_CellEndEdit;

            addMapsButton = new Button { Text = "Добавить карты...", AutoSize = true };
            removeMapsButton = new Button { Text = "Удалить выбранные", AutoSize = true };
            resetButton = new Button { Text = "Вернуть A-1…E-4", AutoSize = true };
            addMapsButton.Click += AddMapsButton_Click;
            removeMapsButton.Click += RemoveMapsButton_Click;
            resetButton.Click += ResetButton_Click;

            var mapActions = new FlowLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 8)
            };
            mapActions.Controls.Add(addMapsButton);
            mapActions.Controls.Add(removeMapsButton);
            mapActions.Controls.Add(resetButton);

            summaryLabel = new Label
            {
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 8)
            };

            outputPathTextBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Text = Path.Combine(this.mapsDirectory, "Global_Map.PNG")
            };
            outputBrowseButton = new Button
            {
                Text = "Обзор...",
                AutoSize = true,
                Margin = new Padding(8, 0, 0, 0)
            };
            outputBrowseButton.Click += OutputBrowseButton_Click;

            var outputLayout = new TableLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 8)
            };
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            outputLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            outputLayout.Controls.Add(new Label
            {
                Text = "Файл PNG:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 3, 8, 0)
            }, 0, 0);
            outputLayout.Controls.Add(outputPathTextBox, 1, 0);
            outputLayout.Controls.Add(outputBrowseButton, 2, 0);

            statusLabel = new Label
            {
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = SystemColors.GrayText,
                Text = "Готово к экспорту"
            };
            exportButton = new Button
            {
                Text = "Экспорт",
                AutoSize = true,
                MinimumSize = new Size(100, 30)
            };
            cancelButton = new Button
            {
                Text = "Отмена",
                AutoSize = true,
                MinimumSize = new Size(100, 30),
                DialogResult = DialogResult.Cancel
            };
            exportButton.Click += ExportButton_Click;

            var footer = new TableLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0)
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.Controls.Add(statusLabel, 0, 0);
            footer.Controls.Add(exportButton, 1, 0);
            footer.Controls.Add(cancelButton, 2, 0);
            exportButton.Margin = new Padding(8, 0, 8, 0);
            cancelButton.Margin = new Padding(0);

            root.Controls.Add(instructionsLabel, 0, 0);
            root.Controls.Add(mapsGrid, 0, 1);
            root.Controls.Add(mapActions, 0, 2);
            root.Controls.Add(summaryLabel, 0, 3);
            root.Controls.Add(outputLayout, 0, 4);
            root.Controls.Add(footer, 0, 5);
            Controls.Add(root);

            AcceptButton = exportButton;
            CancelButton = cancelButton;
            FormClosing += PngExportForm_FormClosing;

            ResetToDefaultLayout();
        }

        internal static IReadOnlyList<MapPngPlacement> CreateDefaultPlacements(string mapsDirectory)
        {
            string fullMapsDirectory = Path.GetFullPath(mapsDirectory);
            var placements = new List<MapPngPlacement>(
                DefaultGridColumnCount * DefaultGridRowCount);

            for (int row = 1; row <= DefaultGridRowCount; row++)
            {
                for (int column = 1; column <= DefaultGridColumnCount; column++)
                {
                    char areaLetter = (char)('A' + column - 1);
                    string expectedPath = Path.Combine(
                        fullMapsDirectory,
                        $"{areaLetter}-{row}.map");

                    placements.Add(new MapPngPlacement(
                        ResolveVisuallyEquivalentCPath(expectedPath, areaLetter, row),
                        column,
                        row));
                }
            }

            return placements;
        }

        private static string ResolveVisuallyEquivalentCPath(
            string expectedPath,
            char areaLetter,
            int row)
        {
            if (File.Exists(expectedPath) || areaLetter != 'C')
                return expectedPath;

            string? directory = Path.GetDirectoryName(expectedPath);
            if (string.IsNullOrWhiteSpace(directory))
                return expectedPath;

            string cyrillicPath = Path.Combine(directory, $"\u0421-{row}.map");
            return File.Exists(cyrillicPath) ? cyrillicPath : expectedPath;
        }

        private void ResetToDefaultLayout()
        {
            mapsGrid.Rows.Clear();
            foreach (MapPngPlacement placement in CreateDefaultPlacements(mapsDirectory))
                AddPlacementRow(placement.FilePath, placement.Column, placement.Row);

            UpdateLayoutSummary();
        }

        private void AddPlacementRow(string filePath, int column, int row)
        {
            mapsGrid.Rows.Add(filePath, column, row, null);
        }

        private void MapsGrid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != browseColumn.Index)
                return;

            BrowseForMap(mapsGrid.Rows[e.RowIndex]);
        }

        private void MapsGrid_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
        {
            UpdateLayoutSummary();
        }

        private void BrowseForMap(DataGridViewRow row)
        {
            string currentPath = Convert.ToString(row.Cells[fileColumn.Index].Value)?.Trim() ?? "";
            string initialDirectory = mapsDirectory;
            if (!string.IsNullOrWhiteSpace(currentPath))
            {
                try
                {
                    string? currentDirectory = Path.GetDirectoryName(Path.GetFullPath(currentPath));
                    if (!string.IsNullOrWhiteSpace(currentDirectory) && Directory.Exists(currentDirectory))
                        initialDirectory = currentDirectory;
                }
                catch
                {
                    // Некорректный вручную введённый путь не должен мешать открыть диалог.
                }
            }

            using var dialog = new OpenFileDialog
            {
                InitialDirectory = initialDirectory,
                Filter = "Map Files (*.map)|*.map",
                Title = "Выбор файла карты",
                DefaultExt = "map",
                Multiselect = false,
                CheckFileExists = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            row.Cells[fileColumn.Index].Value = dialog.FileName;
            UpdateLayoutSummary();
        }

        private void AddMapsButton_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                InitialDirectory = Directory.Exists(mapsDirectory)
                    ? mapsDirectory
                    : AppDomain.CurrentDomain.BaseDirectory,
                Filter = "Map Files (*.map)|*.map",
                Title = "Добавление карт в раскладку",
                DefaultExt = "map",
                Multiselect = true,
                CheckFileExists = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            foreach (string filePath in dialog.FileNames)
            {
                (int column, int row) = FindFirstFreePosition();
                AddPlacementRow(filePath, column, row);
            }

            UpdateLayoutSummary();
        }

        private (int Column, int Row) FindFirstFreePosition()
        {
            var occupied = new HashSet<(int Column, int Row)>();
            foreach (DataGridViewRow gridRow in mapsGrid.Rows)
            {
                if (TryReadPositiveInt(gridRow.Cells[columnColumn.Index].Value, out int column) &&
                    TryReadPositiveInt(gridRow.Cells[rowColumn.Index].Value, out int row))
                {
                    occupied.Add((column, row));
                }
            }

            for (int row = 1; ; row++)
            {
                for (int column = 1; column <= DefaultGridColumnCount; column++)
                {
                    if (!occupied.Contains((column, row)))
                        return (column, row);
                }
            }
        }

        private void RemoveMapsButton_Click(object? sender, EventArgs e)
        {
            var rowIndexes = mapsGrid.SelectedRows
                .Cast<DataGridViewRow>()
                .Select(row => row.Index)
                .OrderByDescending(index => index)
                .ToList();

            if (rowIndexes.Count == 0 && mapsGrid.CurrentRow != null)
                rowIndexes.Add(mapsGrid.CurrentRow.Index);

            foreach (int rowIndex in rowIndexes)
                mapsGrid.Rows.RemoveAt(rowIndex);

            UpdateLayoutSummary();
        }

        private void ResetButton_Click(object? sender, EventArgs e)
        {
            ResetToDefaultLayout();
        }

        private void OutputBrowseButton_Click(object? sender, EventArgs e)
        {
            string currentPath = outputPathTextBox.Text.Trim();
            string initialDirectory = mapsDirectory;
            string fileName = "Global_Map.PNG";

            try
            {
                if (!string.IsNullOrWhiteSpace(currentPath))
                {
                    string fullCurrentPath = Path.GetFullPath(currentPath);
                    string? currentDirectory = Path.GetDirectoryName(fullCurrentPath);
                    if (!string.IsNullOrWhiteSpace(currentDirectory) && Directory.Exists(currentDirectory))
                        initialDirectory = currentDirectory;

                    string currentFileName = Path.GetFileName(fullCurrentPath);
                    if (!string.IsNullOrWhiteSpace(currentFileName))
                        fileName = currentFileName;
                }
            }
            catch
            {
                // Диалог всё равно откроется в каталоге карт с безопасным именем по умолчанию.
            }

            using var dialog = new SaveFileDialog
            {
                InitialDirectory = Directory.Exists(initialDirectory)
                    ? initialDirectory
                    : AppDomain.CurrentDomain.BaseDirectory,
                FileName = fileName,
                Filter = "PNG Image (*.png)|*.png",
                Title = "Сохранить объединённую карту",
                DefaultExt = "png",
                AddExtension = true,
                OverwritePrompt = false
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
                outputPathTextBox.Text = dialog.FileName;
        }

        private async void ExportButton_Click(object? sender, EventArgs e)
        {
            bool exportedSuccessfully = false;
            try
            {
                mapsGrid.EndEdit();
                IReadOnlyList<MapPngPlacement> placements = ReadPlacements();
                string outputPath = NormalizeOutputPath(outputPathTextBox.Text);
                outputPathTextBox.Text = outputPath;

                if (File.Exists(outputPath) && MessageBox.Show(
                    this,
                    $"Файл уже существует:\n{outputPath}\n\nЗаменить его?",
                    "Экспорт PNG",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                {
                    statusLabel.Text = "Экспорт отменён";
                    return;
                }

                SetBusyState(true);
                Size exportedSize = await RunOnStaThread(() => exportMaps(
                    placements,
                    outputPath,
                    ReportProgress));

                statusLabel.Text = $"Готово: {exportedSize.Width}×{exportedSize.Height} px";
                MessageBox.Show(
                    this,
                    $"Карты успешно экспортированы в файл:\n{Path.GetFullPath(outputPath)}",
                    "Экспорт PNG",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                exportedSuccessfully = true;
            }
            catch (Exception ex)
            {
                string details = ex is FileNotFoundException fileNotFound &&
                                 !string.IsNullOrWhiteSpace(fileNotFound.FileName)
                    ? $"{ex.Message}\n{fileNotFound.FileName}"
                    : ex.Message;

                statusLabel.Text = "Экспорт не выполнен";
                MessageBox.Show(
                    this,
                    details,
                    "Ошибка экспорта PNG",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetBusyState(false);
            }

            if (exportedSuccessfully)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private static Task<T> RunOnStaThread<T>(Func<T> action)
        {
            var completion = new TaskCompletionSource<T>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    completion.SetResult(action());
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
            })
            {
                IsBackground = true,
                Name = "MM map PNG export"
            };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return completion.Task;
        }

        private void PngExportForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (isExporting && e.CloseReason == CloseReason.UserClosing)
                e.Cancel = true;
        }

        private IReadOnlyList<MapPngPlacement> ReadPlacements()
        {
            if (mapsGrid.Rows.Count == 0)
                throw new InvalidOperationException("Добавьте хотя бы одну карту для экспорта.");

            var placements = new List<MapPngPlacement>(mapsGrid.Rows.Count);
            foreach (DataGridViewRow gridRow in mapsGrid.Rows)
            {
                int displayRowNumber = gridRow.Index + 1;
                string filePath = Convert.ToString(gridRow.Cells[fileColumn.Index].Value)?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    mapsGrid.CurrentCell = gridRow.Cells[fileColumn.Index];
                    throw new InvalidOperationException(
                        $"В записи {displayRowNumber} не выбран файл карты.");
                }
                if (!string.Equals(
                    Path.GetExtension(filePath),
                    ".map",
                    StringComparison.OrdinalIgnoreCase))
                {
                    mapsGrid.CurrentCell = gridRow.Cells[fileColumn.Index];
                    throw new InvalidOperationException(
                        $"В записи {displayRowNumber} выбран файл без расширения .map.");
                }

                if (!TryReadPositiveInt(gridRow.Cells[columnColumn.Index].Value, out int column))
                {
                    mapsGrid.CurrentCell = gridRow.Cells[columnColumn.Index];
                    throw new InvalidOperationException(
                        $"В записи {displayRowNumber} укажите положительный номер столбца.");
                }

                if (!TryReadPositiveInt(gridRow.Cells[rowColumn.Index].Value, out int row))
                {
                    mapsGrid.CurrentCell = gridRow.Cells[rowColumn.Index];
                    throw new InvalidOperationException(
                        $"В записи {displayRowNumber} укажите положительный номер строки.");
                }

                string fullPath = Path.IsPathRooted(filePath)
                    ? Path.GetFullPath(filePath)
                    : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, filePath));
                placements.Add(new MapPngPlacement(fullPath, column, row));
            }

            return placements;
        }

        private static string NormalizeOutputPath(string outputPath)
        {
            string normalized = outputPath.Trim();
            if (string.IsNullOrWhiteSpace(normalized))
                throw new InvalidOperationException("Укажите имя экспортируемого PNG-файла.");

            if (string.IsNullOrWhiteSpace(Path.GetExtension(normalized)))
                normalized += ".PNG";

            return Path.IsPathRooted(normalized)
                ? Path.GetFullPath(normalized)
                : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, normalized));
        }

        private static bool TryReadPositiveInt(object? value, out int result)
        {
            return int.TryParse(Convert.ToString(value), out result) && result > 0;
        }

        private void UpdateLayoutSummary()
        {
            int maximumColumn = 0;
            int maximumRow = 0;
            int missingFiles = 0;

            foreach (DataGridViewRow gridRow in mapsGrid.Rows)
            {
                if (TryReadPositiveInt(gridRow.Cells[columnColumn.Index].Value, out int column))
                    maximumColumn = Math.Max(maximumColumn, column);
                if (TryReadPositiveInt(gridRow.Cells[rowColumn.Index].Value, out int row))
                    maximumRow = Math.Max(maximumRow, row);

                string filePath = Convert.ToString(gridRow.Cells[fileColumn.Index].Value)?.Trim() ?? "";
                bool fileExists = false;
                bool hasMapExtension = string.Equals(
                    Path.GetExtension(filePath),
                    ".map",
                    StringComparison.OrdinalIgnoreCase);
                if (!string.IsNullOrWhiteSpace(filePath))
                {
                    try
                    {
                        string fullPath = Path.IsPathRooted(filePath)
                            ? Path.GetFullPath(filePath)
                            : Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, filePath));
                        fileExists = File.Exists(fullPath);
                    }
                    catch
                    {
                        fileExists = false;
                    }
                }

                DataGridViewCell fileCell = gridRow.Cells[fileColumn.Index];
                bool isUsableMapFile = fileExists && hasMapExtension;
                fileCell.Style.BackColor = isUsableMapFile ? SystemColors.Window : Color.MistyRose;
                fileCell.ToolTipText = !hasMapExtension && !string.IsNullOrWhiteSpace(filePath)
                    ? "Ожидается файл с расширением .map"
                    : fileExists
                        ? ""
                        : "Файл не найден";
                if (!isUsableMapFile)
                    missingFiles++;
            }

            string dimensions = maximumColumn > 0 && maximumRow > 0
                ? $" Сетка: {maximumColumn}×{maximumRow}; PNG: " +
                  $"{(long)maximumColumn * mapPixelSize.Width}×" +
                  $"{(long)maximumRow * mapPixelSize.Height} px."
                : "";
            string missing = missingFiles > 0
                ? $" Проблемных файлов: {missingFiles} (выделены красным)."
                : "";
            summaryLabel.Text = $"Карт: {mapsGrid.Rows.Count}.{dimensions}{missing}";
        }

        private void SetBusyState(bool isBusy)
        {
            isExporting = isBusy;
            UseWaitCursor = isBusy;
            mapsGrid.Enabled = !isBusy;
            addMapsButton.Enabled = !isBusy;
            removeMapsButton.Enabled = !isBusy;
            resetButton.Enabled = !isBusy;
            outputPathTextBox.Enabled = !isBusy;
            outputBrowseButton.Enabled = !isBusy;
            exportButton.Enabled = !isBusy;
            cancelButton.Enabled = !isBusy;

            if (isBusy)
            {
                statusLabel.ForeColor = SystemColors.ControlText;
                statusLabel.Text = "Подготовка экспорта...";
                statusLabel.Refresh();
            }
        }

        private void ReportProgress(int current, int total, string filePath)
        {
            if (IsDisposed || Disposing)
                return;

            if (InvokeRequired)
            {
                Invoke(new Action<int, int, string>(ReportProgress), current, total, filePath);
                return;
            }

            statusLabel.Text = string.Equals(filePath, "Сохранение PNG", StringComparison.Ordinal)
                ? "Сохранение PNG..."
                : $"Карта {current} из {total}: {Path.GetFileName(filePath)}";
            statusLabel.Refresh();
        }
    }
}
