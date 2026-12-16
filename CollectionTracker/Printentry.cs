using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace CollectionTracker {

	public class Printentry : TrackerPage {

		//Properties
		private Printing printref;
		private Entrylist<TreatmentEntry> treatments;
		private Entrylist<FieldEntry> fields;
		private List<Entrylist<FieldEntry>> faces;
		private Entrylist<ImageEntry> images;

		//Controls
		private TrackerPanel listPanel;
		private ComboBox setBox;
		private ComboBox cardBox;
		private Button addFaceButton;
		private Button saveButton;
		private Button returnButton;
		private Button autoArtButton;
		private Button addRAFButton;
		private Button copyRAFButton;
		private Button addEffectsButton;
		private Button addWatermarkButton;
		private Button addMarkerButton;
		private Button addIndicatorButton;
		private Button addDisplayArtistButton;

		//Static modified field identifiers
		public static bool SetsAltered = true;
		public static bool CardsAltered = true;

		//Static card/set dropdown references
		public static ComboBox SetBox = null;
		public static ComboBox CardBox = null;

		//Constructor
		public Printentry(Printing print) : base() {

			//Panel
			listPanel = Utils.GenerateTrackerPanel(Utils.CenterRect(new Size(800, panel.Height - 25), panel.Size, new Point(0, 0)));
			listPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
			listPanel.AutoScroll = true;

			//Suspend
			listPanel.SuspendLayout();

			//Set
			Label setLabel = Utils.GenerateLabel(new Rectangle(0, 0, 100, 30), "Set");
			setBox = Utils.GenerateComboBox(new Rectangle(105, 0, 675, 30), ComboBoxStyle.DropDownList, true);
			listPanel.Controls.Add(setLabel);
			listPanel.Controls.Add(setBox);
			SetBox = setBox;

			//Card
			Label cardLabel = Utils.GenerateLabel(new Rectangle(0, 35, 100, 30), "Card");
			cardBox = Utils.GenerateComboBox(new Rectangle(105, 35, 675, 30), ComboBoxStyle.DropDownList, true);
			listPanel.Controls.Add(cardLabel);
			listPanel.Controls.Add(cardBox);
			CardBox = cardBox;

			//Field lists
			treatments = null;
			fields = null;
			images = null;
			faces = new List<Entrylist<FieldEntry>>();

			//Add face button
			addFaceButton = Utils.GenerateButton(new Rectangle(0, 70, 30, 30), "+");
			addFaceButton.Click += AddFace;
			listPanel.Controls.Add(addFaceButton);

			//Save button
			saveButton = Utils.GenerateButton(new Rectangle(35, 70, 100, 30), "Save");
			saveButton.Click += SavePrinting;
			listPanel.Controls.Add(saveButton);

			//Return button
			returnButton = Utils.GenerateButton(new Rectangle(140, 70, 100, 30), "Return");
			returnButton.Click += ReturnToDetails;
			listPanel.Controls.Add(returnButton);

			//Copy RAF button
			copyRAFButton = Utils.GenerateButton(new Rectangle(listPanel.Width - (100 + SCROLL_MARGIN), 70, 100, 30), "Copy RAF");
			copyRAFButton.Click += CopyRAF;
			listPanel.Controls.Add(copyRAFButton);

			//Add RAF button
			addRAFButton = Utils.GenerateButton(new Rectangle(copyRAFButton.Left - (100 + PANEL_MARGIN), 70, 100, 30), "Add RAF");
			addRAFButton.Click += AddRAF;
			listPanel.Controls.Add(addRAFButton);

			//Auto art button
			autoArtButton = Utils.GenerateButton(new Rectangle(addRAFButton.Left - (100 + PANEL_MARGIN), 70, 100, 30), "Auto Art");
			autoArtButton.Click += AutoArt;
			listPanel.Controls.Add(autoArtButton);

			//Field adders
			addIndicatorButton = Utils.GenerateButton(new Rectangle(listPanel.Width - (100 + SCROLL_MARGIN), 105, 100, 30), "Indicator");
			addIndicatorButton.Click += AddIndicator;
			listPanel.Controls.Add(addIndicatorButton);
			addMarkerButton = Utils.GenerateButton(new Rectangle(addIndicatorButton.Left - (100 + PANEL_MARGIN), 105, 100, 30), "Marker");
			addMarkerButton.Click += AddMarker;
			listPanel.Controls.Add(addMarkerButton);
			addWatermarkButton = Utils.GenerateButton(new Rectangle(addMarkerButton.Left - (100 + PANEL_MARGIN), 105, 100, 30), "Watermark");
			addWatermarkButton.Click += AddWatermark;
			listPanel.Controls.Add(addWatermarkButton);
			addEffectsButton = Utils.GenerateButton(new Rectangle(addWatermarkButton.Left - (100 + PANEL_MARGIN), 105, 100, 30), "Effects");
			addEffectsButton.Click += AddEffects;
			listPanel.Controls.Add(addEffectsButton);
			addDisplayArtistButton = Utils.GenerateButton(new Rectangle(listPanel.Width - (100 + SCROLL_MARGIN), 140, 100, 30), "Disp Artist");
			addDisplayArtistButton.Click += AddDisplayArtist;
			listPanel.Controls.Add(addDisplayArtistButton);

			//Resume
			listPanel.ResumeLayout();

			//Load
			LoadPrinting(print);

			//Add to panel
			panel.Controls.Add(listPanel);

		}

		//Load printing
		public void LoadPrinting(Printing print = null) {

			//References
			printref = print;

			//Context
			TrackerForm.FieldContext = FieldContext.PRINT;

			//Suspend
			listPanel.SuspendLayout();

			//Sets
			if (SetsAltered) {
				setBox.SuspendLayout();
				setBox.Items.Clear();
				setBox.Items.AddRange(TrackerForm.Catalog.Sets.ToArray());
				setBox.ResumeLayout();
				SetsAltered = false;
			}
			if (printref  != null)
				setBox.SelectedItem = printref.Set;

			//Cards
			if (CardsAltered) {
				cardBox.SuspendLayout();
				cardBox.Items.Clear();
				cardBox.Items.AddRange(TrackerForm.Catalog.Cards.ToArray());
				cardBox.ResumeLayout();
				CardsAltered = false;
			}
			if (printref != null)
				cardBox.SelectedItem = printref.Card;

			//Treatments
			if (treatments != null) {
				listPanel.Controls.Remove(treatments.Panel);
				treatments.Panel.Dispose();
			}
			List<string> treatmentList;
			if (printref != null)
				treatmentList = printref.Treatments.Select(t => t.Name).ToList();
			else if (Utils.DefaultTreatments.ContainsKey(TrackerForm.Catalog.Game))
				treatmentList = Utils.DefaultTreatments[TrackerForm.Catalog.Game];
			else
				treatmentList = new List<string>();
			treatments = new Entrylist<TreatmentEntry>(this, "Treatments", TreatmentEntry.GenerateEntries(treatmentList));
			treatments.OnListResize += OnFieldsResized;
			listPanel.Controls.Add(treatments.Panel);

			//Fields
			if (fields != null) {
				listPanel.Controls.Remove(fields.Panel);
				fields.Panel.Dispose();
			}
			Dictionary<string, string> fieldDict;
			if (printref != null)
				fieldDict = printref.Fields;
			else {
				fieldDict = new Dictionary<string, string>();
				if (Utils.DefaultPrintFields.ContainsKey(TrackerForm.Catalog.Game)) {
					foreach (string fieldName in Utils.DefaultPrintFields[TrackerForm.Catalog.Game])
						fieldDict.Add(fieldName, "");
				}
			}
			fields = new Entrylist<FieldEntry>(this, "Fields", FieldEntry.GenerateEntries(fieldDict));
			fields.OnListResize += OnFieldsResized;
			listPanel.Controls.Add(fields.Panel);

			//Faces
			for (int i = 0; i < faces.Count; ++i) {
				listPanel.Controls.Remove(faces[i].Panel);
				faces[i].Panel.Dispose();
			}
			faces.Clear();
			if (printref != null) {
				foreach (Face face in printref.Faces) {
					Entrylist<FieldEntry> fieldList = new Entrylist<FieldEntry>(this, "Face", FieldEntry.GenerateEntries(face.Fields));
					fieldList.OnListEmpty += OnFaceEmpty;
					fieldList.OnListResize += OnFieldsResized;
					faces.Add(fieldList);
					listPanel.Controls.Add(fieldList.Panel);
				}
			}

			//Images
			if (images != null) {
				listPanel.Controls.Remove(images.Panel);
				images.Panel.Dispose();
			}
			images = new Entrylist<ImageEntry>(this, "Images", printref == null ? new List<ImageEntry>() : ImageEntry.GenerateEntries(printref.ImagePaths));
			images.OnListResize += OnFieldsResized;
			listPanel.Controls.Add(images.Panel);

			//Resume
			listPanel.ResumeLayout();

			//Resize
			OnFieldsResized();

		}

		//Add or remove sets and cards from dropdowns
		public static void RemoveCard(Card card) {
			if (CardBox == null || CardsAltered)
				return;
			if (!CardBox.Items.Contains(card))
				MessageBox.Show("Card not contained in list!");
			else
				CardBox.Items.Remove(card);
		}
		public static void AddCard(Card card) {
			if (CardBox == null || CardsAltered)
				return;
			if (CardBox.Items.Contains(card))
				MessageBox.Show("Card already in list!");
			else
				CardBox.Items.Add(card);
		}
		public static void RemoveSet(Set set) {
			if (SetBox == null || SetsAltered)
				return;
			if (!SetBox.Items.Contains(set))
				MessageBox.Show("Set not contained in list!");
			else
				SetBox.Items.Remove(set);
		}
		public static void AddSet(Set set) {
			if (SetBox == null || SetsAltered)
				return;
			if (SetBox.Items.Contains(set))
				MessageBox.Show("Set already in list!");
			else
				SetBox.Items.Add(set);
		}

		//Add face
		private void AddFace(object sender, EventArgs e) {
			Entrylist<FieldEntry> fieldList = new Entrylist<FieldEntry>(this, "Face", FieldEntry.GenerateEntries(new Dictionary<string, string>()));
			fieldList.OnListEmpty += OnFaceEmpty;
			fieldList.OnListResize += OnFieldsResized;
			faces.Add(fieldList);
			listPanel.Controls.Add(fieldList.Panel);
			OnFieldsResized();
		}

		//On empty
		private void OnFaceEmpty(Entrylist<FieldEntry> list) {
			if (!faces.Contains(list))
				return;
			faces.Remove(list);
			listPanel.Controls.Remove(list.Panel);
			list.Panel.Dispose();
		}

		//On resize
		private void OnFieldsResized() {
			listPanel.SuspendLayout();
			Point pos = new Point(0, 70);
			treatments.Panel.Location = pos;
			pos.Y += treatments.Panel.Height + 5;
			fields.Panel.Location = pos;
			pos.Y += fields.Panel.Height + 5;
			foreach (Entrylist<FieldEntry> face in faces) {
				face.Panel.Location = pos;
				pos.Y += face.Panel.Height + 5;
			}
			addFaceButton.Location = pos;
			pos.Y += 35;
			images.Panel.Location = pos;
			pos.Y += images.Panel.Height + 5;
			saveButton.Location = pos;
			returnButton.Location = pos.Add(105, 0);
			copyRAFButton.Location = pos.Add(listPanel.Width - (100 + SCROLL_MARGIN), 0);
			addRAFButton.Location = pos.Add(copyRAFButton.Left - (100 + PANEL_MARGIN), 0);
			autoArtButton.Location = pos.Add(addRAFButton.Left - (100 + PANEL_MARGIN), 0);
			addIndicatorButton.Location = pos.Add(listPanel.Width - (100 + SCROLL_MARGIN), 35);
			addMarkerButton.Location = pos.Add(addIndicatorButton.Left - (100 + PANEL_MARGIN), 35);
			addWatermarkButton.Location = pos.Add(addMarkerButton.Left - (100 + PANEL_MARGIN), 35);
			addEffectsButton.Location = pos.Add(addWatermarkButton.Left - (100 + PANEL_MARGIN), 35);
			addDisplayArtistButton.Location = pos.Add(listPanel.Width - (100 + SCROLL_MARGIN), 70);
			listPanel.ResumeLayout();
		}

		//Save
		private void SavePrinting(object sender, EventArgs e) {

			//Skip if invalid references
			if (setBox.SelectedItem == null || !(setBox.SelectedItem is Set set)) {
				MessageBox.Show("Invalid set reference!");
				return;
			}
			if (cardBox.SelectedItem == null || !(cardBox.SelectedItem is Card card)) {
				MessageBox.Show("Invalid card reference!");
				return;
			}

			//Faces
			List<Dictionary<string, string>> faceDicts = new List<Dictionary<string, string>>();
			foreach (Entrylist<FieldEntry> face in faces)
				faceDicts.Add(FieldEntry.GetEntryDict(face.Entries));

			//Copy to existing print ref
			if (printref != null) {

				//Copy data
				printref.CopySet(set);
				printref.CopyCard(card);
				printref.CopyTreatments(TreatmentEntry.GetEntryList(treatments.Entries));
				printref.CopyFields(FieldEntry.GetEntryDict(fields.Entries), faceDicts);
				printref.CopyImgPaths(ImageEntry.GetEntryList(images.Entries));

				//Autofill and return
				AutofillFields(set, card);
				ReturnToDetails();

			}

			//Generate new printing
			else {

				//Generate printing and add to catalog
				Printing print = new Printing();
				print.CopySet(set);
				print.CopyCard(card);
				print.CopyTreatments(TreatmentEntry.GetEntryList(treatments.Entries));
				print.CopyFields(FieldEntry.GetEntryDict(fields.Entries), faceDicts);
				print.CopyImgPaths(ImageEntry.GetEntryList(images.Entries));
				TrackerForm.Catalog.Printings.Add(print);

				//Autofill next
				AutofillFields(set, card);

			}

			//Clear ref
			printref = null;

		}

		//Return
		private void ReturnToDetails(object sender = null, EventArgs e = null) {
			if (printref != null)
				TrackerForm.Instance.SetPage<Detailpage>(printref: printref);
		}

		#region Autofill & Shortcuts

		//Autofill fields
		private void AutofillFields(Set set, Card card) {
			if (TrackerForm.Catalog.Game == Game.MTG)
				AutofillMTG(set, card);
			else if (TrackerForm.Catalog.Game == Game.YGO)
				AutofillYGO(set, card);
			else if (TrackerForm.Catalog.Game == Game.PKMN)
				AutofillPKMN(set, card);
		}

		//Fetch image file
		private void AutoArt(object sender, EventArgs e) {
			if (setBox.SelectedItem == null || !(setBox.SelectedItem is Set set)) {
				MessageBox.Show("Invalid set reference!");
				return;
			}
			string cn = fields.Entries.FirstOrDefault(fe => fe.Field.Equals("cn"))?.Value;
			if (!string.IsNullOrWhiteSpace(cn)) {
				string prefix = "";
				int width = 3;
				while (cn.Length > 0 && !char.IsNumber(cn[0])) {
					prefix += cn[0];
					cn = cn.Substring(1);
				}
				while (cn.Length > 0 && !char.IsNumber(cn[cn.Length - 1]))
					cn = cn.Substring(0, cn.Length - 1);
				width = cn.Length;
				while (cn.Length > 0 && cn[0] == '0')
					cn = cn.Substring(1);
				if (!string.IsNullOrWhiteSpace(cn) && int.TryParse(cn, out int value)) {
					cn = prefix + value.ToString().PadLeft(width, '0');
					images.ClearRows();
					if (Utils.ResourcePaths.ContainsKey(TrackerForm.Catalog.Game)) {
						string path = Utils.ResourcePaths[TrackerForm.Catalog.Game] + "sets/" + set.Code + '/' + cn;
						if (Utils.ImageExistsAtPath(path, out path))
							images.AddRow(new ImageEntry(path));
						else {
							char suffix = 'a';
							while (Utils.ImageExistsAtPath(path + suffix, out string newPath)) {
								images.AddRow(new ImageEntry(newPath));
								++suffix;
							}
						}
					}
				}
			}
		}

		//Add RAF
		private void AddRAF(object sender, EventArgs e) {
			if (!fields.Entries.Select(fe => fe.Field).Contains("artid"))
				fields.AddRow(new FieldEntry("artid", ""));
			if (!fields.Entries.Select(fe => fe.Field).Contains("rarity"))
				fields.AddRow(new FieldEntry("rarity", ""));
			if (!fields.Entries.Select(fe => fe.Field).Contains("artist"))
				fields.AddRow(new FieldEntry("artist", ""));
			if (!fields.Entries.Select(fe => fe.Field).Contains("flavor"))
				fields.AddRow(new FieldEntry("flavor", ""));
			if (!fields.Entries.Select(fe => fe.Field).Contains("frame"))
				fields.AddRow(new FieldEntry("frame", ""));
		}

		//Copy RAF
		private void CopyRAF(object sender, EventArgs e) {
			foreach (FieldEntry entry in fields.Entries) {
				if (entry.Field.Equals("printcopy") || entry.Field.Equals("framecopy") || entry.Field.Equals("artcopy")) {
					Printing print = TrackerForm.Catalog.Printings.FirstOrDefault(p => p.GetField("printid").Equals(entry.Value));
					if (print != null) {
						if (print.TryGetField("artid", out string artid)) {
							fields.AddRow(new FieldEntry("artid", artid));
							fields.MoveRow(entry, 1);
						}
						if (print.TryGetField("rarity", out string rarity)) {
							fields.AddRow(new FieldEntry("rarity", rarity));
							fields.MoveRow(entry, 1);
						}
						if (print.TryGetField("artist", out string artist)) {
							fields.AddRow(new FieldEntry("artist", artist));
							fields.MoveRow(entry, 1);
						}
						if (print.TryGetField("displayartist", out string displayartist)) {
							fields.AddRow(new FieldEntry("displayartist", displayartist));
							fields.MoveRow(entry, 1);
						}
						if (print.TryGetField("flavor", out string flavor)) {
							fields.AddRow(new FieldEntry("flavor", flavor));
							fields.MoveRow(entry, 1);
						}
						if (!fields.Entries.Select(fe => fe.Field).Contains("frame")) {
							fields.AddRow(new FieldEntry("frame", ""));
							fields.MoveRow(entry, 1);
						}
						break;
					}
				}
			}
		}

		//Add fields
		private void AddEffects(object sender, EventArgs e) => AddField("effects");
		private void AddWatermark(object sender, EventArgs e) => AddField("watermark");
		private void AddMarker(object sender, EventArgs e) => AddField("marker");
		private void AddIndicator(object sender, EventArgs e) => AddField("indicator");
		private void AddField(string field) {
			if (!fields.Entries.Select(fe => fe.Field).Contains(field))
				fields.AddRow(new FieldEntry(field, ""));
		}

		//Add and populate display artist field
		private void AddDisplayArtist(object sender, EventArgs e) {

			//Find artist field, return if it doesn't exist
			int artIndex = -1;
			for (int i = 0; i < fields.Entries.Count; ++i) {
				if (fields.Entries[i].Field.Equals("artist")) {
					artIndex = i;
					break;
				}
			}
			if (artIndex == -1)
				return;

			//Split artists if necessary and generate displayartist string
			string displayArtist = "";
			string artist = fields.Entries[artIndex].Value;
			if (!artist.Contains(" // "))
				displayArtist = "<s|a:" + artist + ">" + artist + "</s>";
			else {
				List<string> artists = Utils.SplitString(artist, " // ").ToList();
				foreach (string art in artists) {
					if (displayArtist.Length > 0)
						displayArtist += " & ";
					displayArtist += "<s|a:" + art + ">" + art + "</s>";
				}
			}

			//Create displayartist entry and move adjacent to artist field
			int dArtIndex = -1;
			FieldEntry entry = null;
			for (int i = 0; i < fields.Entries.Count; ++i) {
				if (fields.Entries[i].Field.Equals("displayartist")) {
					entry = fields.Entries[i];
					dArtIndex = i;
					break;
				}
			}
			if (entry == null) {
				entry = new FieldEntry("displayartist", displayArtist);
				dArtIndex = fields.Entries.Count;
				fields.AddRow(entry);
			}
			fields.MoveRow(entry, (artIndex + 1) - dArtIndex);

		}

		#region MTG

		//Autofill MTG fields
		private void AutofillMTG(Set set, Card card) {
			string cn = fields.Entries.FirstOrDefault(fe => fe.Field.Equals("cn"))?.Value;
			if (!string.IsNullOrWhiteSpace(cn)) {
				string prefix = "";
				int width = 3;
				while (cn.Length > 0 && !char.IsNumber(cn[0])) {
					prefix += cn[0];
					cn = cn.Substring(1);
				}
				while (cn.Length > 0 && !char.IsNumber(cn[cn.Length - 1]))
					cn = cn.Substring(0, cn.Length - 1);
				width = cn.Length;
				while (cn.Length > 0 && cn[0] == '0')
					cn = cn.Substring(1);
				if (!string.IsNullOrWhiteSpace(cn) && int.TryParse(cn, out int value)) {
					++value;
					cn = prefix + value.ToString().PadLeft(width, '0');
					fields.Entries.FirstOrDefault(fe => fe.Field.Equals("cn"))?.SetValue(cn);
					images.ClearRows();
					fields.Entries.FirstOrDefault(fe => fe.Field.Equals("printid"))?.SetValue(prefix.ToLower() + set.Code.ToLower() + '/' + value.ToString());
					if (Utils.ResourcePaths.ContainsKey(TrackerForm.Catalog.Game)) {
						string path = Utils.ResourcePaths[TrackerForm.Catalog.Game] + "sets/" + set.Code + '/' + cn;
						if (Utils.ImageExistsAtPath(path, out path))
							images.AddRow(new ImageEntry(path));
						else {
							char suffix = 'a';
							while (Utils.ImageExistsAtPath(path + suffix, out string newPath)) {
								images.AddRow(new ImageEntry(newPath));
								++suffix;
							}
						}
					}
				}
			}
			foreach (FieldEntry entry in fields.Entries) {
				if (!Utils.KeepableFields.Contains(entry.Field))
					entry.SetValue();
				entry.OnFieldChanged();
			}
			while (faces.Count > 0)
				faces[0].ClearRows();
			if (card.TryGetField("name", out string name) && !name.Equals("_"))
				cardBox.SelectedIndex = -1;
		}

		#endregion

		#region YGO

		//Autofill MTG fields
		private void AutofillYGO(Set set, Card card) {
			string cn = fields.Entries.FirstOrDefault(fe => fe.Field.Equals("cn"))?.Value;
			if (!string.IsNullOrWhiteSpace(cn)) {
				while (cn.Length > 0 && !char.IsNumber(cn[0]))
					cn = cn.Substring(1);
				while (cn.Length > 0 && !char.IsNumber(cn[cn.Length - 1]))
					cn = cn.Substring(0, cn.Length - 1);
				int width = cn.Length;
				while (cn.Length > 0 && cn[0] == '0')
					cn = cn.Substring(1);
				if (string.IsNullOrWhiteSpace(cn))
					cn = "0";
				if (int.TryParse(cn, out int value)) {
					++value;
					cn = value.ToString().PadLeft(width, '0');
					fields.Entries.FirstOrDefault(fe => fe.Field.Equals("cn"))?.SetValue(cn);
					images.ClearRows();
					fields.Entries.FirstOrDefault(fe => fe.Field.Equals("printid"))?.SetValue(set.Code.ToUpper() + "-EN" + cn);
					if (Utils.ResourcePaths.ContainsKey(TrackerForm.Catalog.Game)) {
						string path = Utils.ResourcePaths[TrackerForm.Catalog.Game] + "sets/" + set.Code + "/EN" + cn;
						if (Utils.ImageExistsAtPath(path, out path))
							images.AddRow(new ImageEntry(path));
						else {
							char suffix = 'a';
							while (Utils.ImageExistsAtPath(path + suffix, out string newPath)) {
								images.AddRow(new ImageEntry(newPath));
								++suffix;
							}
						}
					}
				}
			}
			foreach (FieldEntry entry in fields.Entries) {
				if (!Utils.KeepableFields.Contains(entry.Field))
					entry.SetValue();
				entry.OnFieldChanged();
			}
			while (faces.Count > 0)
				faces[0].ClearRows();
			if (card.TryGetField("name", out string name) && !name.Equals("_"))
				cardBox.SelectedIndex = -1;
		}

		#endregion

		#region PKMN

		//Autofill MTG fields
		private void AutofillPKMN(Set set, Card card) {
			string cn = fields.Entries.FirstOrDefault(fe => fe.Field.Equals("cn"))?.Value;
			if (!string.IsNullOrWhiteSpace(cn)) {
				string prefix = "";
				while (cn.Length > 0 && !char.IsNumber(cn[0])) {
					prefix += cn[0];
					cn = cn.Substring(1);
				}
				while (cn.Length > 0 && !char.IsNumber(cn[cn.Length - 1]))
					cn = cn.Substring(0, cn.Length - 1);
				int width = cn.Length;
				while (cn.Length > 0 && cn[0] == '0')
					cn = cn.Substring(1);
				if (!string.IsNullOrWhiteSpace(cn) && int.TryParse(cn, out int value)) {
					++value;
					cn = prefix + value.ToString().PadLeft(width, '0');
					fields.Entries.FirstOrDefault(fe => fe.Field.Equals("cn"))?.SetValue(cn);
					images.ClearRows();
					fields.Entries.FirstOrDefault(fe => fe.Field.Equals("printid"))?.SetValue(set.Code.ToLower() + '/' + prefix + value.ToString());
					if (Utils.ResourcePaths.ContainsKey(TrackerForm.Catalog.Game)) {
						string path = Utils.ResourcePaths[TrackerForm.Catalog.Game] + "sets/" + set.Code + '/' + cn;
						if (Utils.ImageExistsAtPath(path, out path))
							images.AddRow(new ImageEntry(path));
						else {
							char suffix = 'a';
							while (Utils.ImageExistsAtPath(path + suffix, out string newPath)) {
								images.AddRow(new ImageEntry(newPath));
								++suffix;
							}
						}
					}
				}
			}
			foreach (FieldEntry entry in fields.Entries) {
				if (!Utils.KeepableFields.Contains(entry.Field))
					entry.SetValue();
				entry.OnFieldChanged();
			}
			while (faces.Count > 0)
				faces[0].ClearRows();
			if (card.TryGetField("name", out string name) && !name.Equals("_"))
				cardBox.SelectedIndex = -1;
		}

		#endregion

		#endregion

	}

}
