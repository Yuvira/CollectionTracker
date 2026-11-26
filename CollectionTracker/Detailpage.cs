using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace CollectionTracker {

	//Detail page
	public class Detailpage : TrackerPage {

		#region Print List Row Class

		//Print list row
		private class DetailPrintrow {

			//Properties
			private Detailpage parent;
			private Label symbol;
			private Label label;
			private Printing print;
			private bool isCurrent;

			//Accessors
			public Label Symbol => symbol;
			public Label Label => label;
			private string PrintID => print != null ? print.GetField("printid") : "???";

			//Constructor
			public DetailPrintrow(Detailpage parent, Printing print, int count, int yPos, int width, bool isCurrent) {
				this.parent = parent;
				this.print = print;
				this.isCurrent = isCurrent;
				symbol = Utils.GenerateLabel(
					new Rectangle(LEFT_PAD, yPos, TEXT_HEIGHT, TEXT_HEIGHT),
					count > 0 ? count.ToString() : "★",
					Utils.FONT_DEFAULT,
					count > 0 ? Utils.THEME.ForeColor : GetRarityColor()
				);
				label = Utils.GenerateLabel(
					new Rectangle(LEFT_PAD + TEXT_HEIGHT, yPos, width - TEXT_HEIGHT, TEXT_HEIGHT),
					PrintID.ToUpper() + " - " + print.Set.Name,
					Utils.FONT_UNDERLINE,
					isCurrent ? Utils.THEME.ForeColor : Utils.THEME.TextSearchLink
				);
				symbol.TextAlign = ContentAlignment.MiddleCenter;
				label.MouseEnter += ShowCardtip;
				label.MouseLeave += HideCardtip;
				label.MouseUp += MouseUp;
			}

			//Update
			public void UpdatePrintID(Printing print, bool newCurrent, int count) {
				this.print = print;
				symbol.Text = count > 0 ? count.ToString() : "★";
				symbol.ForeColor = count > 0 ? Utils.THEME.ForeColor : GetRarityColor();
				label.Text = (PrintID.ToUpper() + " - " + print.Set.Name).Replace("&", "&&");
				label.ForeColor = newCurrent ? Utils.THEME.ForeColor : Utils.THEME.TextSearchLink;
				isCurrent = newCurrent;
			}

			//Get rarity from print id
			private Color GetRarityColor() {
				if (print == null || !print.TryGetField("rarity", out string rarity) || !Utils.RarityColors.ContainsKey(rarity.ToLower()))
					return Utils.THEME.BackColor;
				return Utils.RarityColors[rarity.ToLower()];
			}

			//Copy
			private void MouseUp(object sender, MouseEventArgs e) {
				if (e.Button == MouseButtons.Right)
					Clipboard.SetText(PrintID);
				if (!isCurrent && (e.Button == MouseButtons.Left ||  e.Button == MouseButtons.Right))
					parent.LoadCardtip(PrintID);
			}

			//Cardtip functions
			private void ShowCardtip(object sender, EventArgs e) => parent.ShowCardtip(label, PrintID, true);
			private void HideCardtip(object sender, EventArgs e) => parent.HideCardtip();

		}

		#endregion

		#region Tooltip & Cardtip Classes

		//Tooltip object
		public class Tooltip {

			//Properties
			private Detailpage parent;
			private Control control;
			private string text;
			private bool parentToTooltip;

			//Constructor
			public Tooltip(Detailpage parent, Control control, string text, bool parentToTooltip = false) {
				this.parent = parent;
				this.control = control;
				this.text = text;
				this.parentToTooltip = parentToTooltip;
				this.control.MouseEnter += ShowTooltip;
				this.control.MouseLeave += HideTooltip;
			}

			//Tooltip functions
			private void ShowTooltip(object sender, EventArgs e) => parent.ShowTooltip(parentToTooltip ? parent.tooltipPanel : control, text);
			private void HideTooltip(object sender, EventArgs e) => parent.HideTooltip();

		}

		//Cardtip object
		public class Cardtip {

			//Properties
			private Detailpage parent;
			private Control control;
			private string printid;
			private int parentToTooltip;

			//Constructor
			public Cardtip(Detailpage parent, Control control, string printid, int parentToTooltip = 0) {
				this.parent = parent;
				this.control = control;
				this.printid = printid;
				this.parentToTooltip = parentToTooltip;
				this.control.MouseEnter += ShowCardtip;
				this.control.MouseLeave += HideCardtip;
				this.control.Click += LoadCardtip;
			}

			//Cardtip functions
			private void ShowCardtip(object sender, EventArgs e) => parent.ShowCardtip(parentToTooltip > 0 ? (parentToTooltip == 1 ? parent.tooltipPanel : parent.nestedTooltipPanel) : control, printid);
			private void HideCardtip(object sender, EventArgs e) => parent.HideCardtip();
			private void LoadCardtip(object sender, EventArgs e) => parent.LoadCardtip(printid);

		}

		//Search link object
		public class SearchLink {

			//Properties
			private Detailpage parent;
			private Control control;
			private string searchString;

			//Constructor
			public SearchLink(Detailpage parent, Control control, string searchString) {
				this.parent = parent;
				this.control = control;
				this.searchString = searchString;
				this.control.Click += Search;
				this.control.MouseEnter += ShowSearchtip;
				this.control.MouseLeave += HideSearchtip;
			}

			//Search function
			private void ShowSearchtip(object sender, EventArgs e) => parent.ShowSearchtip(control, searchString);
			private void HideSearchtip(object sender, EventArgs e) => parent.HideSearchtip();
			private void Search(object sender, EventArgs e) => TrackerForm.Instance.SetPage<Printlist>(searchTerms: searchString);

		}

		#endregion

		#region Field Adder

		//Field adder
		private class FieldAdder {

			//Properties
			private Detailpage parent;
			private string field;
			private ComboBox box;
			private Button addButton;
			private Button refreshButton;

			//Accessors
			public List<Control> Controls => new List<Control> { box, addButton, refreshButton };

			//Constructor
			public FieldAdder(Detailpage parent, string field, int yPos) {
				this.parent = parent;
				this.field = field;
				box = Utils.GenerateComboBox(new Rectangle(5, yPos, 190, BUTTON_HEIGHT), ComboBoxStyle.DropDown, true);
				addButton = Utils.GenerateButton(new Rectangle(200, yPos, 100, BUTTON_HEIGHT), "Add");
				refreshButton = Utils.GenerateButton(new Rectangle(305, yPos, 100, BUTTON_HEIGHT), "Refresh");
				addButton.Click += AddField;
				refreshButton.Click += Refresh;
			}

			//Add to printing
			private void AddField(object sender, EventArgs e) => AddField();
			public void AddField() {
				if (string.IsNullOrEmpty(box.Text)) {
					if (parent.Printing.HasField(field))
						parent.Printing.Fields.Remove(field);
				}
				else {
					if (parent.Printing.HasField(field))
						parent.Printing.Fields[field] = box.Text;
					else
						parent.Printing.Fields.Add(field, box.Text);
				}
				parent.UpdateDebug();
			}

			//Refresh values
			private void Refresh(object sender, EventArgs e) => Refresh();
			public void Refresh() {
				box.Items.Clear();
				box.Items.AddRange(TrackerForm.Catalog.Printings.Select(p => p.GetField(field)).SelectMany(f => Utils.SplitString(f, " // ")).Distinct().ToArray());
			}

		}

		#endregion

		//Constants
		private const int MAX_WIDTH = 1300;
		private const int NAV_WIDTH = 200;
		private const int FILTER_WIDTH = 150;
		private const int IMAGE_WIDTH = 400;
		private const int IMAGE_HEIGHT = 540;
		private const int IMAGE_ROT_MIN_WIDTH = 400;
		private const int IMAGE_ROT_MIN_HEIGHT = 300;
		private const int IMAGE_ROT_MAX_WIDTH = 730;
		private const int IMAGE_ROT_MAX_HEIGHT = 540;
		private const int CARDTIP_WIDTH = 250;
		private const int CARDTIP_HEIGHT = 350;
		private const int TOOLTIP_WIDTH = 300;
		private const string FILTER_ALL = "All";
		private const string FILTER_PRINTS = "Unique Prints";
		private const string FILTER_FRAMES = "Unique Frames";
		private const string FILTER_ART = "Unique Art";

		//Properties
		private Printing printing;
		private Printing prevListPrint;
		private Printing nextListPrint;
		private List<Printing> refPrints;
		private List<Printing> listPrints;
		private int refIndex;
		private int imgIndex;
		private bool viewData;
		private List<DetailTreatmentPanel> treatmentPanels;
		private List<DetailPrintrow> printRows;
		private List<DetailPrintrow> printCopyRows;
		private List<Tooltip> tooltips;
		private List<Cardtip> cardtips;
		private List<SearchLink> searchLinks;
		private RotateFlipType imgRotateType;
		private bool imgRotated;
		private bool imgExpanded;

		//Controls
		private Button navButtonLeft;
		private Button navButtonRight;
		private Button refButtonBack;
		private Button refButtonForward;
		private Button setFrameWatermark;
		private ComboBox filterBox;
		private Label filterLabel;
		private CheckBox sharedSetBox;
		private PictureBox imgBox;
		private Button rotateImageButton;
		private Label indexLabel;
		private Label favoriteLabel;
		private Panel contentPanel;
		private ComboBox moveToBox;
		private TextBox newTreatmentBox1;
		private TextBox newTreatmentBox2;
		private List<TrackerPanel> dataPanels;
		private List<TrackerPanel> borderPanels;
		private TrackerPanel viewPanel;
		private TrackerPanel printPanel;
		private TrackerPanel printCopyPanel;
		private Label printCopyHeader;
		private Button newArtIDButton;
		private Button highArtIDButton;
		private TextBox setIDBox;
		private Button setIDButton;
		private Button setAllIDButton;
		private Button miscIDButton;
		private Button copyRAFButton;
		private Button copyRAButton;
		private Button incrementAllIDsButton;
		private Button pasteFlavorButton;
		private Panel tooltipPanel;
		private Panel nestedTooltipPanel;
		private Label searchTip;
		private PictureBox cardtipBox;
		private PictureBox cardtipBox2;
		private TrackerPanel bottomRight;

		//Frame debug controls
		private Label debugLabel;
		private FieldAdder frameField;
		private FieldAdder effectsField;
		private FieldAdder watermarkField;
		private FieldAdder markerField;
		private FieldAdder indicatorField;

		//Filter index
		private static int FilterIndex = 0;
		private static bool ShowSharedSets = true;
		private static string NewTreatmentText1 = "";
		private static string NewTreatmentText2 = "";

		//Accessors
		public Printing Printing => printing;
		public List<Tooltip> Tooltips => tooltips;
		public List<Cardtip> Cardtips => cardtips;
		public List<SearchLink> SearchLinks => searchLinks;

		//Constructor
		public Detailpage(Printing printing) : base() {

			//Initial values
			refIndex = 0;
			refPrints = new List<Printing> { printing };
			listPrints = new List<Printing>();
			dataPanels = new List<TrackerPanel>();
			borderPanels = new List<TrackerPanel>();
			treatmentPanels = new List<DetailTreatmentPanel>();
			printRows = new List<DetailPrintrow>();
			printCopyRows = new List<DetailPrintrow>();
			imgRotateType = RotateFlipType.RotateNoneFlipNone;
			imgRotated = false;
			imgExpanded = false;
			moveToBox = null;
			newTreatmentBox1 = null;
			newTreatmentBox2 = null;

			//Nav buttons
			navButtonLeft = Utils.GenerateButton(new Rectangle(0, PANEL_MARGIN, NAV_WIDTH, BUTTON_HEIGHT), "");
			navButtonLeft.Anchor = AnchorStyles.Top;
			navButtonLeft.Click += NavLeft;
			navButtonRight = Utils.GenerateButton(new Rectangle(0, PANEL_MARGIN, NAV_WIDTH, BUTTON_HEIGHT), "");
			navButtonRight.Anchor = AnchorStyles.Top;
			navButtonRight.Click += NavRight;

			//Ref buttons
			refButtonBack = Utils.GenerateButton(new Rectangle(0, PANEL_MARGIN, BUTTON_HEIGHT, BUTTON_HEIGHT), "<");
			refButtonBack.Anchor = AnchorStyles.Top;
			refButtonBack.Click += RefBack;
			refButtonForward = Utils.GenerateButton(new Rectangle(0, PANEL_MARGIN, BUTTON_HEIGHT, BUTTON_HEIGHT), ">");
			refButtonForward.Anchor = AnchorStyles.Top;
			refButtonForward.Click += RefForward;

			//Frame and watermark shortcut
			setFrameWatermark = Utils.GenerateButton(new Rectangle(0, PANEL_MARGIN, NAV_WIDTH, BUTTON_HEIGHT), "Frame/Watermark");
			setFrameWatermark.Anchor = AnchorStyles.Top;
			setFrameWatermark.Click += SetFrameWatermark;

			//Filter box
			filterBox = Utils.GenerateComboBox(new Rectangle(0, PANEL_MARGIN, FILTER_WIDTH, BUTTON_HEIGHT), ComboBoxStyle.DropDownList, false);
			filterBox.Anchor = AnchorStyles.Top;
			filterBox.Items.AddRange(new string[] { FILTER_ALL, FILTER_PRINTS, FILTER_FRAMES, FILTER_ART });
			filterBox.SelectedIndex = FilterIndex;
			filterBox.SelectedValueChanged += FilterChanged;
			int width = Utils.MeasureWidth("Filter");
			filterLabel = Utils.GenerateLabel(new Rectangle(0, PANEL_MARGIN + 5, width, TEXT_HEIGHT), "Filter");
			filterLabel.Anchor = AnchorStyles.Top;

			//Shared set checkbox
			sharedSetBox = Utils.GenerateCheckbox(new Rectangle(0, PANEL_MARGIN, 200, TEXT_HEIGHT), ShowSharedSets, "Show shared sets");
			sharedSetBox.Anchor = AnchorStyles.Top;
			sharedSetBox.CheckedChanged += FilterChanged;

			//Content panel
			int yPos = BUTTON_HEIGHT + (PANEL_MARGIN * 2);
			contentPanel = Utils.GeneratePanel(new Rectangle(0, yPos, 0, panel.Height - (yPos + PANEL_MARGIN)));
			contentPanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
			contentPanel.AutoScroll = true;

			//Tooltips
			tooltips = new List<Tooltip>();
			cardtips = new List<Cardtip>();
			searchLinks = new List<SearchLink>();
			tooltipPanel = Utils.GeneratePanel(new Rectangle(0, 0, TOOLTIP_WIDTH, TEXT_HEIGHT));
			tooltipPanel.Hide();
			nestedTooltipPanel = Utils.GeneratePanel(new Rectangle(0, 0, TOOLTIP_WIDTH, TEXT_HEIGHT));
			nestedTooltipPanel.Hide();
			searchTip = Utils.GenerateLabel(new Rectangle(0, 0, 0, TEXT_HEIGHT), "");
			searchTip.Hide();
			cardtipBox = Utils.GeneratePictureBox(new Rectangle(0, 0, CARDTIP_WIDTH, CARDTIP_HEIGHT));
			cardtipBox.Hide();
			cardtipBox2 = Utils.GeneratePictureBox(new Rectangle(0, 0, CARDTIP_WIDTH, CARDTIP_HEIGHT));
			cardtipBox2.Hide();
			contentPanel.Controls.Add(tooltipPanel);
			contentPanel.Controls.Add(nestedTooltipPanel);
			contentPanel.Controls.Add(searchTip);
			contentPanel.Controls.Add(cardtipBox);
			contentPanel.Controls.Add(cardtipBox2);

			//Image box
			imgBox = Utils.GeneratePictureBox(new Rectangle(5, 5, IMAGE_WIDTH, IMAGE_HEIGHT));
			imgBox.MouseMove += OnHoverImage;
			imgBox.MouseLeave += OnLeaveImage;
			imgBox.MouseUp += OnClickImage;
			contentPanel.Controls.Add(imgBox);

			//Edit card
			Button editCardButton = Utils.GenerateButton(new Rectangle(5, imgBox.Bottom + PANEL_MARGIN, 100, BUTTON_HEIGHT), "Edit Card");
			editCardButton.Click += EditCard;
			contentPanel.Controls.Add(editCardButton);

			//Edit print
			Button editPrintButton = Utils.GenerateButton(new Rectangle(editCardButton.Right + PANEL_MARGIN, imgBox.Bottom + PANEL_MARGIN, 100, BUTTON_HEIGHT), "Edit Print");
			editPrintButton.Click += EditPrint;
			contentPanel.Controls.Add(editPrintButton);

			//Rotate image
			rotateImageButton = Utils.GenerateButton(new Rectangle(editPrintButton.Right + PANEL_MARGIN, imgBox.Bottom + PANEL_MARGIN, 100, BUTTON_HEIGHT), "Rotate");
			rotateImageButton.Click += RotateImage;
			contentPanel.Controls.Add(rotateImageButton);

			//New card
			Button newCardButton = Utils.GenerateButton(new Rectangle(5, editCardButton.Bottom + PANEL_MARGIN, 100, BUTTON_HEIGHT), "New Card");
			newCardButton.Click += NewCard;
			contentPanel.Controls.Add(newCardButton);

			//Set landscape rotation
			Button setLandscapeButton = Utils.GenerateButton(new Rectangle(newCardButton.Right + PANEL_MARGIN, editCardButton.Bottom + PANEL_MARGIN, 100, BUTTON_HEIGHT), "Landscape");
			setLandscapeButton.Click += SetLandscape;
			contentPanel.Controls.Add(setLandscapeButton);

			//Index
			indexLabel = Utils.GenerateLabel(new Rectangle(0, 555, 0, TEXT_HEIGHT), "");
			contentPanel.Controls.Add(indexLabel);

			//Favorite
			width = Utils.MeasureWidth("Favorite");
			favoriteLabel = Utils.GenerateLabel(new Rectangle(imgBox.Right - width, indexLabel.Bottom + PANEL_MARGIN, width, TEXT_HEIGHT), "Favorite");
			favoriteLabel.Click += ToggleFavorite;
			contentPanel.Controls.Add(favoriteLabel);

			//Views
			viewPanel = Utils.GenerateTrackerPanel(new Rectangle(410, 5, 450, BUTTON_HEIGHT + 10));
			RadioButton cardViewButton = Utils.GenerateRadioButton(new Rectangle(5, 5, 217, BUTTON_HEIGHT), "Card Data");
			cardViewButton.Checked = true;
			cardViewButton.CheckedChanged += SetViewCardData;
			viewPanel.Controls.Add(cardViewButton);
			RadioButton printViewButton = Utils.GenerateRadioButton(new Rectangle(228, 5, 217, BUTTON_HEIGHT), "Owned Printings");
			printViewButton.CheckedChanged += SetViewOwnedPrintings;
			viewPanel.Controls.Add(printViewButton);
			contentPanel.Controls.Add(viewPanel);

			//Print panels
			printPanel = Utils.GenerateTrackerPanel(new Rectangle(865, 5, 400, TOP_PAD + TEXT_HEIGHT + BOTTOM_PAD));
			printPanel.Controls.Add(Utils.GenerateLabel(new Rectangle(LEFT_PAD, TOP_PAD, printPanel.Width - (LEFT_PAD * 2), TEXT_HEIGHT), "Printings"));
			contentPanel.Controls.Add(printPanel);
			printCopyPanel = Utils.GenerateTrackerPanel(new Rectangle(865, 5, 400, TOP_PAD + TEXT_HEIGHT + BOTTOM_PAD));
			printCopyHeader = Utils.GenerateLabel(new Rectangle(LEFT_PAD, TOP_PAD, printPanel.Width - (LEFT_PAD * 2), TEXT_HEIGHT), "Identical Prints");
			printCopyPanel.Controls.Add(printCopyHeader);
			contentPanel.Controls.Add(printCopyPanel);
			printCopyPanel.Hide();

			//Art ID setters
			newArtIDButton = Utils.GenerateButton(new Rectangle(865, printCopyPanel.Bottom + PANEL_MARGIN, 197, BUTTON_HEIGHT), "New Art ID");
			newArtIDButton.Click += NewArtID;
			contentPanel.Controls.Add(newArtIDButton);
			highArtIDButton = Utils.GenerateButton(new Rectangle(1068, printCopyPanel.Bottom + PANEL_MARGIN, 197, BUTTON_HEIGHT), "Highest Art ID");
			highArtIDButton.Click += HighArtID;
			contentPanel.Controls.Add(highArtIDButton);
			setIDBox = Utils.GenerateTextBox(new Rectangle(865, newArtIDButton.Bottom + PANEL_MARGIN, 97, BUTTON_HEIGHT), "");
			contentPanel.Controls.Add(setIDBox);
			setIDButton = Utils.GenerateButton(new Rectangle(966, setIDBox.Top, 97, BUTTON_HEIGHT), "Set Art ID");
			setIDButton.Click += SetArtID;
			contentPanel.Controls.Add(setIDButton);
			setAllIDButton = Utils.GenerateButton(new Rectangle(1067, setIDBox.Top, 97, BUTTON_HEIGHT), "Set All ID");
			setAllIDButton.Click += SetAllArtID;
			contentPanel.Controls.Add(setAllIDButton);
			miscIDButton = Utils.GenerateButton(new Rectangle(1168, setIDBox.Top, 97, BUTTON_HEIGHT), "Misc. ID");
			miscIDButton.Click += MiscArtID;
			contentPanel.Controls.Add(miscIDButton);
			incrementAllIDsButton = Utils.GenerateButton(new Rectangle(1067, setAllIDButton.Bottom + PANEL_MARGIN, 197, BUTTON_HEIGHT), "+1 All IDs");
			incrementAllIDsButton.Click += IncrementAllIDs;
			contentPanel.Controls.Add(incrementAllIDsButton);

			//Print data copier
			copyRAFButton = Utils.GenerateButton(new Rectangle(865, setIDBox.Bottom + PANEL_MARGIN, 195, BUTTON_HEIGHT), "Copy RAF");
			copyRAFButton.Click += CopyRAF;
			contentPanel.Controls.Add(copyRAFButton);
			copyRAButton = Utils.GenerateButton(new Rectangle(865, copyRAFButton.Bottom + PANEL_MARGIN, 195, BUTTON_HEIGHT), "Copy Rarity/Artist");
			copyRAButton.Click += CopyRarityArtist;
			contentPanel.Controls.Add(copyRAButton);
			pasteFlavorButton = Utils.GenerateButton(new Rectangle(1067, copyRAFButton.Bottom + PANEL_MARGIN, 198, BUTTON_HEIGHT), "Paste Flavor");
			pasteFlavorButton.Click += PasteFlavor;
			contentPanel.Controls.Add(pasteFlavorButton);

			//Debug data
			debugLabel = Utils.GenerateLabel(new Rectangle(imgBox.Left, newCardButton.Bottom + PANEL_MARGIN, imgBox.Width * 3, TEXT_HEIGHT * 6), "", Utils.FONT_MONOSPACE);
			contentPanel.Controls.Add(debugLabel);
			frameField = new FieldAdder(this, "frame", debugLabel.Bottom + 5);
			contentPanel.Controls.AddRange(frameField.Controls.ToArray());
			effectsField = new FieldAdder(this, "effects", debugLabel.Bottom + 40);
			contentPanel.Controls.AddRange(effectsField.Controls.ToArray());
			watermarkField = new FieldAdder(this, "watermark", debugLabel.Bottom + 75);
			contentPanel.Controls.AddRange(watermarkField.Controls.ToArray());
			markerField = new FieldAdder(this, "marker", debugLabel.Bottom + 110);
			contentPanel.Controls.AddRange(markerField.Controls.ToArray());
			indicatorField = new FieldAdder(this, "indicator", debugLabel.Bottom + 145);
			contentPanel.Controls.AddRange(indicatorField.Controls.ToArray());
			Button refreshFields = Utils.GenerateButton(new Rectangle(imgBox.Left, debugLabel.Bottom + 180, imgBox.Width, BUTTON_HEIGHT), "Refresh All");
			refreshFields.Click += RefreshFields;
			contentPanel.Controls.Add(refreshFields);

			//Bottom right object for forcing autoscroll height
			bottomRight = Utils.GenerateTrackerPanel(new Rectangle(printPanel.Right + PANEL_MARGIN - 1, 0, 1, 1));
			contentPanel.Controls.Add(bottomRight);

			//Add to panel
			panel.Controls.Add(navButtonLeft);
			panel.Controls.Add(navButtonRight);
			panel.Controls.Add(refButtonBack);
			panel.Controls.Add(refButtonForward);
			panel.Controls.Add(setFrameWatermark);
			panel.Controls.Add(filterBox);
			panel.Controls.Add(sharedSetBox);
			panel.Controls.Add(filterLabel);
			panel.Controls.Add(contentPanel);

			//Click event
			panel.MouseUp += HandleMouseEvent;
			contentPanel.MouseUp += HandleMouseEvent;
			debugLabel.MouseUp += HandleMouseEvent;

			//Set printing
			viewData = true;
			SetPrinting(printing);

			//Resize
			oldWidth = 0;
			OnFormResizeEnd();

		}

		//Set printing
		private void SetPrinting(Printing printing) {

			//Set print reference
			this.printing = printing;

			//Suspend
			contentPanel.SuspendLayout();

			//Hide tool/cardtips
			HideTooltip();
			HideCardtip();

			//Image
			UpdateImage();

			//Print list
			UpdatePrintList();

			//Nav buttons
			UpdateNavButtons();

			//Favorite
			favoriteLabel.ForeColor = printing.Card.Favorite ? Utils.THEME.CardOwnedFavorite : Utils.THEME.ForeColor;

			//Debug data
			UpdateDebug();

			//View
			UpdateView();

			//Resume
			contentPanel.ResumeLayout();

		}

		//Update debug data
		public void UpdateDebug() {
			string debug = "";
			debug += "artid     : " + printing.GetField("artid");
			debug += "\nframe     : " + printing.GetField("frame");
			debug += "\neffects   : " + printing.GetField("effects");
			debug += "\nwatermark : " + printing.GetField("watermark");
			debug += "\nmarker    : " + printing.GetField("marker");
			debug += "\nindicator : " + printing.GetField("indicator");
			debugLabel.Text = debug;
		}

		//Modify card data
		private void EditCard(object sender, EventArgs e) => TrackerForm.Instance.SetPage<Cardentry>(cardref: printing.Card, printref: printing);
		private void NewCard(object sender, EventArgs e) => TrackerForm.Instance.SetPage<Cardentry>(cardref: null, printref: printing);
		private void EditPrint(object sender, EventArgs e) => TrackerForm.Instance.SetPage<Printentry>(printref: printing);
		private void ToggleFavorite(object sender, EventArgs e) {
			printing.Card.ToggleFavorite();
			favoriteLabel.ForeColor = printing.Card.Favorite ? Utils.THEME.CardOwnedFavorite : Utils.THEME.ForeColor;
		}
		private void NewArtID(object sender, EventArgs e) => AddArtID(listPrints.Count > 0 ? listPrints.Select(p => int.TryParse(p.GetField("artid"), out int i) ? i : -1).Max() + 1 : 0);
		private void HighArtID(object sender, EventArgs e) => AddArtID(listPrints.Count > 0 ? listPrints.Select(p => int.TryParse(p.GetField("artid"), out int i) ? i : 0).Max() : 0);
		private void SetArtID(object sender, EventArgs e) => AddArtID(int.TryParse(setIDBox.Text, out int id) ? id : 0);
		private void SetAllArtID(object sender, EventArgs e) {
			if (!int.TryParse(setIDBox.Text, out int id))
				id = 0;
			List<Printing> prints = TrackerForm.Catalog.Printings.Where(p => p.Card == printing.Card && p.GetField("artid").Equals(printing.GetField("artid"))).ToList();
			foreach (Printing print in prints) {
				if (print.HasField("artid"))
					print.Fields["artid"] = id.ToString();
				else
					print.Fields.InsertAt(2, "artid", id.ToString());
			}
			UpdateDebug();
		}
		private void IncrementAllIDs(object sender, EventArgs e) {
			List<Printing> prints = TrackerForm.Catalog.Printings.Where(p => p.Card == printing.Card && p.HasField("artid")).ToList();
			foreach (Printing print in prints) {
				if (int.TryParse(print.GetField("artid"), out int id)) {
					++id;
					print.Fields["artid"] = id.ToString();
				}
			}
			UpdateDebug();
		}
		private void MiscArtID(object sender, EventArgs e) {
			AddArtID(0);
			if (printing.HasField("frame"))
				printing.Fields["frame"] = "Misc.";
			else
				printing.Fields.Add("frame", "Misc.");
			UpdateDebug();
			NavRight(null, null);
		}
		private void AddArtID(int id) {
			if (printing.HasField("artid"))
				printing.Fields["artid"] = id.ToString();
			else
				printing.Fields.InsertAt(2, "artid", id.ToString());
			UpdateDebug();
		}
		private void CopyRAF(object sender, EventArgs e) {
			Printing print = TrackerForm.Catalog.Printings.FirstOrDefault(p => p.GetField("printid").Equals(Clipboard.GetText()));
			if (print != null) {
				if (print.TryGetField("rarity", out string rarity)) {
					if (printing.HasField("rarity"))
						printing.Fields["rarity"] = rarity;
					else
						printing.Fields.Add("rarity", rarity);
				}
				if (print.TryGetField("artist", out string artist)) {
					if (printing.HasField("artist"))
						printing.Fields["artist"] = artist;
					else
						printing.Fields.Add("artist", artist);
				}
				if (print.TryGetField("displayartist", out string displayartist)) {
					if (printing.HasField("displayartist"))
						printing.Fields["displayartist"] = displayartist;
					else
						printing.Fields.Add("displayartist", displayartist);
				}
				if (print.TryGetField("flavor", out string flavor)) {
					if (printing.HasField("flavor"))
						printing.Fields["flavor"] = flavor;
					else
						printing.Fields.Add("flavor", flavor);
				}
				UpdateDebug();
				UpdateView();
			}
		}
		private void CopyRarityArtist(object sender, EventArgs e) {
			Printing print = TrackerForm.Catalog.Printings.FirstOrDefault(p => p.GetField("printid").Equals(Clipboard.GetText()));
			if (print != null) {
				if (print.TryGetField("rarity", out string rarity)) {
					if (printing.HasField("rarity"))
						printing.Fields["rarity"] = rarity;
					else
						printing.Fields.Add("rarity", rarity);
				}
				if (print.TryGetField("artist", out string artist)) {
					if (printing.HasField("artist"))
						printing.Fields["artist"] = artist;
					else
						printing.Fields.Add("artist", artist);
				}
				if (print.TryGetField("displayartist", out string displayartist)) {
					if (printing.HasField("displayartist"))
						printing.Fields["displayartist"] = displayartist;
					else
						printing.Fields.Add("displayartist", displayartist);
				}
				UpdateDebug();
				UpdateView();
			}
		}
		private void PasteFlavor(object sender, EventArgs e) {
			if (printing.HasField("flavor"))
				printing.Fields["flavor"] = Clipboard.GetText();
			else
				printing.Fields.Add("flavor", Clipboard.GetText());
			UpdateDebug();
			UpdateView();
		}
		private void AddTreatments(object sender, EventArgs e) {
			if (!string.IsNullOrWhiteSpace(newTreatmentBox1.Text) && !printing.Treatments.Select(t => t.Name).Contains(newTreatmentBox1.Text))
				printing.Treatments.Add(new Treatment(newTreatmentBox1.Text));
			if (!string.IsNullOrWhiteSpace(newTreatmentBox2.Text) && !printing.Treatments.Select(t => t.Name).Contains(newTreatmentBox2.Text))
				printing.Treatments.Add(new Treatment(newTreatmentBox2.Text));
			UpdateView();
		}

		//Set fields
		private void SetFrameWatermark(object sender, EventArgs e) {
			frameField.AddField();
			watermarkField.AddField();
			UpdateDebug();
		}

		//Set landscape orientation
		private void SetLandscape(object sender, EventArgs e) {
			if (printing.Card.Fields.ContainsKey("orientation"))
				printing.Card.Fields["orientation"] = "landscape";
			else
				printing.Card.Fields.Add("orientation", "landscape");
			UpdateImage(imgIndex);
		}

		//Refresh debug fields
		private void RefreshFields(object sender, EventArgs e) {
			frameField.Refresh();
			effectsField.Refresh();
			watermarkField.Refresh();
			markerField.Refresh();
			indicatorField.Refresh();
		}

		//Resize event
		protected override void OnFormResizeEnd(object sender = null, EventArgs e = null) {
			if (panel.Width >= MAX_WIDTH && oldWidth >= MAX_WIDTH)
				return;
			contentPanel.Width = Math.Min(panel.Width - (PANEL_MARGIN * 2), MAX_WIDTH - (PANEL_MARGIN * 2));
			contentPanel.Left = Math.Max((panel.Width - contentPanel.Width) / 2, PANEL_MARGIN);
			navButtonLeft.Left = contentPanel.Left;
			navButtonRight.Left = contentPanel.Right - NAV_WIDTH;
			refButtonBack.Left = navButtonLeft.Right + PANEL_MARGIN;
			refButtonForward.Left = refButtonBack.Right + PANEL_MARGIN;
			setFrameWatermark.Left = refButtonForward.Right + PANEL_MARGIN;
			filterBox.Left = navButtonRight.Left - (FILTER_WIDTH + PANEL_MARGIN);
			filterLabel.Left = filterBox.Left - (filterLabel.Width + PANEL_MARGIN);
			sharedSetBox.Left = filterLabel.Left - (sharedSetBox.Width + PANEL_MARGIN);
			oldWidth = panel.Width;
		}

		#region Image

		//Set card image
		private void UpdateImage(int index = 0) {
			if (index < 0 || index >= printing.ImagePaths.Count)
				return;
			imgIndex = index;
			if (printing.Card.TryGetBaseOrFaceField("orientation", imgIndex, out string mod)) {
				if (mod.ToLower().Equals("landscape")) {
					imgRotateType = RotateFlipType.Rotate90FlipNone;
					imgBox.Size = new Size(IMAGE_ROT_MIN_WIDTH, IMAGE_ROT_MIN_HEIGHT);
					Utils.TryLoadCardImage(imgBox, printing.ImagePaths[imgIndex], TrackerForm.Catalog.Game);
					imgBox.Image.RotateFlip(RotateFlipType.Rotate90FlipNone);
					rotateImageButton.Visible = true;
					imgRotated = true;
					imgExpanded = false;
					return;
				}
				else if (mod.ToLower().Equals("flip") || mod.ToLower().Equals("aftermath")) {
					if (mod.ToLower().Equals("flip"))
						imgRotateType = RotateFlipType.Rotate180FlipNone;
					else
						imgRotateType = RotateFlipType.Rotate270FlipNone;
					imgBox.Size = new Size(IMAGE_WIDTH, IMAGE_HEIGHT);
					Utils.TryLoadCardImage(imgBox, printing.ImagePaths[imgIndex], TrackerForm.Catalog.Game);
					rotateImageButton.Visible = true;
					imgRotated = false;
					imgExpanded = false;
					return;
				}
			}
			imgRotateType = RotateFlipType.RotateNoneFlipNone;
			imgBox.Size = new Size(IMAGE_WIDTH, IMAGE_HEIGHT);
			Utils.TryLoadCardImage(imgBox, printing.ImagePaths[imgIndex], TrackerForm.Catalog.Game);
			rotateImageButton.Visible = false;
			imgRotated = false;
			imgExpanded = false;
		}

		//Rotate image if it has a rotatable layout
		private void RotateImage(object sender, EventArgs e) {
			if (imgRotateType == RotateFlipType.Rotate90FlipNone || imgRotateType == RotateFlipType.Rotate270FlipNone) {
				if (imgRotated) {
					imgBox.Size = new Size(IMAGE_WIDTH, IMAGE_HEIGHT);
					if (imgRotateType == RotateFlipType.Rotate90FlipNone)
						imgBox.Image.RotateFlip(RotateFlipType.Rotate270FlipNone);
					else
						imgBox.Image.RotateFlip(RotateFlipType.Rotate90FlipNone);
				}
				else {
					imgBox.Size = new Size(IMAGE_ROT_MIN_WIDTH, IMAGE_ROT_MIN_HEIGHT);
					if (imgRotateType == RotateFlipType.Rotate90FlipNone)
						imgBox.Image.RotateFlip(RotateFlipType.Rotate90FlipNone);
					else
						imgBox.Image.RotateFlip(RotateFlipType.Rotate270FlipNone);
				}
				imgRotated = !imgRotated;
			}
			else if (imgRotateType == RotateFlipType.Rotate180FlipNone) {
				imgBox.Image.RotateFlip(RotateFlipType.Rotate180FlipNone);
				imgRotated = !imgRotated;
			}
			imgBox.Refresh();
		}

		//Size horizontal cards on mouse hover
		private void OnHoverImage(object sender, MouseEventArgs e) => ToggleImageHovered(imgRotated && e.X < IMAGE_ROT_MIN_WIDTH && e.Y < IMAGE_ROT_MIN_HEIGHT);
		private void OnLeaveImage(object sender, EventArgs e) => ToggleImageHovered(false);
		private void ToggleImageHovered(bool hovered) {
			if (hovered == imgExpanded || (imgRotateType != RotateFlipType.Rotate90FlipNone && imgRotateType != RotateFlipType.Rotate270FlipNone))
				return;
			if (hovered)
				imgBox.Size = new Size(IMAGE_ROT_MAX_WIDTH, IMAGE_ROT_MAX_HEIGHT);
			else
				imgBox.Size = new Size(IMAGE_ROT_MIN_WIDTH, IMAGE_ROT_MIN_HEIGHT);
			imgExpanded = hovered;
		}

		//Increment image index
		private void OnClickImage(object sender, MouseEventArgs e) {
			if (e.Button == MouseButtons.Left) {
				if (printing.ImagePaths.Count < 2)
					return;
				UpdateImage((imgIndex + 1) % printing.ImagePaths.Count);
			}
			else if (e.Button == MouseButtons.Right && printing.TryGetField("printid", out string printid)) {
				if (Utils.CardURLs.ContainsKey(TrackerForm.Catalog.Game))
					Process.Start(Utils.CardURLs[TrackerForm.Catalog.Game] + printid);
			}
			else if (e.Button == MouseButtons.Middle && printing.ImagePaths.Count > imgIndex)
				Process.Start(Path.GetFullPath(printing.ImagePaths[imgIndex]));
		}

		#endregion

		#region Print List

		//Print list
		private void UpdatePrintList() {

			//Update index
			FilterIndex = filterBox.SelectedIndex;
			ShowSharedSets = sharedSetBox.Checked;

			//Initial position
			int panelY = printPanel.Top;

			//Filter string
			string filter = filterBox.SelectedItem.ToString();

			//Clear list
			listPrints.Clear();

			//List prints
			if (printing.Card != null && printing.TryGetField("name", out string name) && !name.Equals("_")) {

				//Suspend
				printPanel.SuspendLayout();
				printCopyPanel.SuspendLayout();

				//Prints with same card
				listPrints.AddRange(TrackerForm.Catalog.Printings.Where(p => p.Card == printing.Card));
				listPrints.Sort(Printing.SortPreferred);

				//Filter unique prints
				List<Printing> prints = new List<Printing>();
				prints.AddRange(listPrints);
				if (filter.Equals(FILTER_ART))
					prints = prints.GroupBy(p => p.ArtID).Select(g => g.First()).ToList();
				else if (filter.Equals(FILTER_FRAMES))
					prints = prints.GroupBy(p => p.FrameID).Select(g => g.First()).ToList();
				else if (filter.Equals(FILTER_PRINTS))
					prints = prints.GroupBy(p => p.PrintID).Select(g => g.First()).ToList();
				if (!sharedSetBox.Checked)
					prints = prints.Where(p => p == printing || p.Set != printing.Set).ToList();

				//Display panel
				panelY += PANEL_MARGIN + UpdatePrintListPanel(prints, ref printRows, printPanel, panelY, !filter.Equals(FILTER_ALL));

				//Get filtered prints
				if (!filter.Equals(FILTER_ALL)) {

					//Filter identical prints
					prints.Clear();
					prints.AddRange(listPrints);
					if (filter.Equals(FILTER_ART)) {
						printCopyHeader.Text = "Identical Art";
						prints = prints.Where(p => p.ArtID.Equals(printing.ArtID)).ToList();
					}
					else if (filter.Equals(FILTER_FRAMES)) {
						printCopyHeader.Text = "Identical Frames";
						prints = prints.Where(p => p.FrameID.Equals(printing.FrameID)).ToList();
					}
					else if (filter.Equals(FILTER_PRINTS)) {
						printCopyHeader.Text = "Identical Prints";
						prints = prints.Where(p => p.PrintID.Equals(printing.PrintID)).ToList();
					}

					//Display panel
					if (prints.Count > 1)
						panelY += PANEL_MARGIN + UpdatePrintListPanel(prints, ref printCopyRows, printCopyPanel, panelY, false);
					printCopyPanel.Visible = prints.Count > 1;

				}

				//Hide if not filtering
				else
					printCopyPanel.Hide();

				//Resume
				printPanel.ResumeLayout();
				printCopyPanel.ResumeLayout();

			}

			//Hide if invalid card reference
			else {
				while (printRows.Count > 0) {
					panel.Controls.Remove(printRows[0].Symbol);
					panel.Controls.Remove(printRows[0].Label);
					printRows[0].Symbol.Dispose();
					printRows[0].Label.Dispose();
					printRows.RemoveAt(0);
				}
				printPanel.Height = TEXT_HEIGHT + TOP_PAD + BOTTOM_PAD;
				printCopyPanel.Hide();
				panelY = printPanel.Bottom + PANEL_MARGIN;
			}

			//Position buttons
			newArtIDButton.Top = panelY;
			highArtIDButton.Top = panelY;
			setIDBox.Top = newArtIDButton.Bottom + PANEL_MARGIN;
			setIDButton.Top = setIDBox.Top;
			setAllIDButton.Top = setIDBox.Top;
			miscIDButton.Top = setIDBox.Top;
			incrementAllIDsButton.Top = panelY + 70;
			copyRAFButton.Top = panelY + 70;
			copyRAButton.Top = panelY + 105;
			pasteFlavorButton.Top = panelY + 105;

			//Set bottom right
			bottomRight.Top = panelY + cardtipBox.Height;

		}

		//Update print list panel
		private int UpdatePrintListPanel(List<Printing> prints, ref List<DetailPrintrow> rows, TrackerPanel panel, int posY, bool showCount) {

			//Sort and display
			prints.Sort(Printing.SortInverseNewest);
			List<Printing> cardMatches = TrackerForm.Catalog.Printings.Where(p => p.Card == printing.Card).ToList();
			int count;
			for (int i = 0; i < prints.Count; ++i) {
				count = 0;
				if (showCount) {
					if (filterBox.SelectedItem.ToString().Equals(FILTER_ART))
						count = cardMatches.Count(p => p.ArtID == prints[i].ArtID);
					else if (filterBox.SelectedItem.ToString().Equals(FILTER_FRAMES))
						count = cardMatches.Count(p => p.FrameID == prints[i].FrameID);
					else if (filterBox.SelectedItem.ToString().Equals(FILTER_PRINTS))
						count = cardMatches.Count(p => p.PrintID == prints[i].PrintID);
				}
				if (i < rows.Count)
					rows[i].UpdatePrintID(prints[i], prints[i] == printing, count);
				else {
					DetailPrintrow row = new DetailPrintrow(
						this,
						prints[i],
						count,
						TOP_PAD + ((i + 1) * TEXT_HEIGHT),
						panel.Width - (LEFT_PAD * 2),
						prints[i] == printing
					);
					rows.Add(row);
					panel.Controls.Add(row.Symbol);
					panel.Controls.Add(row.Label);
				}
			}

			//Remove unused rows
			while (prints.Count < rows.Count) {
				panel.Controls.Remove(rows[rows.Count - 1].Symbol);
				panel.Controls.Remove(rows[rows.Count - 1].Label);
				rows[rows.Count - 1].Symbol.Dispose();
				rows[rows.Count - 1].Label.Dispose();
				rows.RemoveAt(rows.Count - 1);
			}

			//Panel height
			panel.Height = TOP_PAD + ((prints.Count + 1) * TEXT_HEIGHT) + BOTTOM_PAD;
			panel.Top = posY;
			posY += panel.Height + PANEL_MARGIN;

			//Return
			return panel.Height;

		}

		//Update print list filter
		private void FilterChanged(object sender, EventArgs e) => UpdatePrintList();

		#endregion

		#region Navigation

		//Update navigation
		public void UpdateNavButtons() {
			if (TrackerForm.Instance.FilteredPrints != null && TrackerForm.Instance.FilteredPrints.Contains(printing)) {
				int idx = TrackerForm.Instance.FilteredPrints.IndexOf(printing);
				prevListPrint = TrackerForm.Instance.FilteredPrints[idx == 0 ? TrackerForm.Instance.FilteredPrints.Count - 1 : idx - 1];
				nextListPrint = TrackerForm.Instance.FilteredPrints[(idx + 1) % TrackerForm.Instance.FilteredPrints.Count];
				navButtonLeft.Text = prevListPrint.GetField("name").Replace("&", "&&").CleanFormatMarkers();
				navButtonRight.Text = nextListPrint.GetField("name").Replace("&", "&&").CleanFormatMarkers();
				string str = $"{idx + 1} of {TrackerForm.Instance.FilteredPrints.Count}";
				indexLabel.Text = str;
				indexLabel.Width = Utils.MeasureWidth(str);
				indexLabel.Left = imgBox.Right - indexLabel.Width;
				navButtonLeft.Show();
				navButtonRight.Show();
			}
			else {
				prevListPrint = null;
				nextListPrint = null;
				navButtonLeft.Hide();
				navButtonRight.Hide();
			}
			refButtonBack.Visible = refIndex - 1 >= 0;
			refButtonForward.Visible = refIndex + 1 < refPrints.Count;
		}

		//Navigate
		private void NavLeft(object sender, EventArgs e) {
			if (prevListPrint != null)
				SetPrinting(prevListPrint);
		}
		private void NavRight(object sender, EventArgs e) {
			if (nextListPrint != null)
				SetPrinting(nextListPrint);
		}

		//Navigate references on mouse click
		private void HandleMouseEvent(object sender, MouseEventArgs e) {
			if (e.Button == MouseButtons.XButton2)
				RefForward(sender, e);
			else if (e.Button == MouseButtons.XButton1)
				RefBack(sender, e);
		}

		//References
		private void RefBack(object sender, EventArgs e) {
			if (refIndex - 1 < 0)
				return;
			refPrints[refIndex] = printing;
			--refIndex;
			SetPrinting(refPrints[refIndex]);
		}
		private void RefForward(object sender, EventArgs e) {
			if (refIndex + 1 >= refPrints.Count)
				return;
			refPrints[refIndex] = printing;
			++refIndex;
			SetPrinting(refPrints[refIndex]);
		}

		#endregion

		#region Views

		//Views
		private void SetViewCardData(object sender = null, EventArgs e = null) {
			if (sender != null && sender is RadioButton rb && !rb.Checked)
				return;
			viewData = true;
			UpdateView();
		}
		private void SetViewOwnedPrintings(object sender = null, EventArgs e = null) {
			if (sender != null && sender is RadioButton rb && !rb.Checked)
				return;
			viewData = false;
			UpdateView();
		}

		//Clear data panels and set new view
		private void UpdateView() {

			//Locations
			if (moveToBox != null) {
				moveToBox.Dispose();
				moveToBox = null;
			}
			if (newTreatmentBox1 != null) {
				NewTreatmentText1 = newTreatmentBox1.Text;
				newTreatmentBox1.Dispose();
				newTreatmentBox1 = null;
			}
			if (newTreatmentBox2 != null) {
				NewTreatmentText2 = newTreatmentBox2.Text;
				newTreatmentBox2.Dispose();
				newTreatmentBox2 = null;
			}
			treatmentPanels.Clear();

			//Clear borders
			borderPanels.Clear();
			borderPanels.Add(viewPanel);
			borderPanels.Add(printPanel);
			borderPanels.Add(printCopyPanel);

			//Clear data panels
			foreach (TrackerPanel panel in dataPanels) {
				contentPanel.Controls.Remove(panel);
				panel.Dispose();
			}
			dataPanels.Clear();

			//Clear tooltips and cardtips
			tooltips.Clear();
			cardtips.Clear();
			searchLinks.Clear();

			//Card data
			if (viewData) {
				if (TrackerForm.Catalog.Game == Game.MTG)
					LayoutDataMTG();
				else if (TrackerForm.Catalog.Game == Game.YGO)
					LayoutDataYGO();
				else if (TrackerForm.Catalog.Game == Game.PKMN)
					LayoutDataPKMN();
			}

			//Owned locations
			else
				LayoutOwnedPrintings();

		}

		#endregion

		#region MTG Layout

		#region Panel Coloring

		//Color dictionary
		private static readonly Dictionary<char, Color> MTGTypeColors = new Dictionary<char, Color> {
			{ 'w' , Color.White          },
			{ 'u' , Color.CornflowerBlue },
			{ 'b' , Color.Black          },
			{ 'r' , Color.Red            },
			{ 'g' , Color.Green          },
		};

		//Set panel color
		private void SetPanelColorsMTG(List<TrackerPanel> panels) {
			string color = "";
			if (!printing.Card.TryGetBaseField("color", out color) || string.IsNullOrWhiteSpace(color))
				printing.Card.TryGetBaseField("identity", out color);
			color = color.ToLower();
			foreach (TrackerPanel panel in panels) {
				if (color.Length == 0)
					panel.SetBorder(SystemColors.ControlDarkDark, 3);
				else if (color.Length == 1 && MTGTypeColors.ContainsKey(color[0]))
					panel.SetBorder(MTGTypeColors[color[0]], 3);
				else if (color.Length == 2 && MTGTypeColors.ContainsKey(color[0]) && MTGTypeColors.ContainsKey(color[1])) {
					if (MTGTypeColors.Keys.ToList().IndexOf(color[1]) - MTGTypeColors.Keys.ToList().IndexOf(color[0]) < 3)
						panel.SetBorder(MTGTypeColors[color[0]], MTGTypeColors[color[1]], 3);
					else
						panel.SetBorder(MTGTypeColors[color[1]], MTGTypeColors[color[0]], 3);
				}
				else if (color.Length > 2)
					panel.SetBorder(Color.Yellow, 3);
				else
					panel.SetBorder(Utils.THEME.ForeColor, 1);
				panel.Refresh();
			}
		}

		#endregion

		//Data layout
		private void LayoutDataMTG() {

			//Y Position
			Point textPos = new Point(LEFT_PAD, TOP_PAD);
			int panelY = PANEL_MARGIN;
			int panelIdx = 0;

			//Print faces
			for (int i = -1; i < printing.Card.Faces.Count; ++i) {

				//Position
				textPos.Y = TOP_PAD;

				//Panel
				TrackerPanel facePanel;
				if (panelIdx < dataPanels.Count) {
					facePanel = dataPanels[panelIdx];
					facePanel.SuspendLayout();
					facePanel.Top = panelY;
					foreach (Control control in facePanel.Controls)
						control.Dispose();
				}
				else {
					facePanel = Utils.GenerateTrackerPanel(new Rectangle(imgBox.Right + PANEL_MARGIN, panelY, (printPanel.Left - imgBox.Right) - (PANEL_MARGIN * 2), 0));
					facePanel.SuspendLayout();
				}

				//Name and cost
				int titleHeight = 0;
				if (printing.Card.TryGetFaceField("name", i, out string name))
					titleHeight = Math.Max(titleHeight, LINE_SPACING + GenerateDescription($"<b>{name}", facePanel, textPos, false));
				if (printing.Card.TryGetFaceField("cost", i, out string cost))
					titleHeight = Math.Max(titleHeight, LINE_SPACING + GenerateDescription(cost, facePanel, textPos, false, true));
				textPos.Y += titleHeight;

				//Flavor name
				if (printing.TryGetFaceField("name", i, out string flavorName)) {
					textPos.Y -= LINE_SPACING;
					textPos.Y += LINE_SPACING + GenerateDescription($"<i>{flavorName}", facePanel, textPos, false);
				}

				//Type line
				if (printing.Card.TryGetFaceField("type", i, out string type))
					textPos.Y += LINE_SPACING + GenerateDescription($"<b>{type}", facePanel, textPos, false);

				//Oracle text
				if (printing.Card.TryGetFaceField("oracle", i, out string oracle))
					textPos.Y += LINE_SPACING + GenerateDescription(oracle, facePanel, textPos);

				//Power and toughness
				bool hasPower = printing.Card.TryGetFaceField("power", i, out string power);
				bool hasToughness = printing.Card.TryGetFaceField("toughness", i, out string toughness);
				bool hasLoyalty = printing.Card.TryGetFaceField("loyalty", i, out string loyalty);
				bool hasDefense = printing.Card.TryGetFaceField("defense", i, out string defense);
				if (hasPower || hasToughness || hasLoyalty || hasDefense) {
					string pt = "";
					if (hasPower && hasToughness)
						pt = $"{power} / {toughness}";
					else if (hasPower)
						pt = $"{power} Power";
					else if (hasToughness)
						pt = $"{toughness} Toughness";
					if (hasLoyalty && !string.IsNullOrEmpty(pt))
						pt = $"{loyalty} Loyalty, {pt}";
					else if (hasLoyalty)
						pt = $"{loyalty} Loyalty";
					if (hasDefense && !string.IsNullOrEmpty(pt))
						pt = $"{defense} Defense, {pt}";
					else if (hasDefense)
						pt = $"{defense} Defense";
					textPos.Y += LINE_SPACING + GenerateDescription($"<b>{pt}", facePanel, textPos, false, true);
				}

				//Delete panel if no content
				if (textPos.Y == TOP_PAD) {
					facePanel.Dispose();
					continue;
				}

				//Panel height
				facePanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
				panelY += facePanel.Height + 5;

				//Add to content
				if (!borderPanels.Contains(facePanel))
					borderPanels.Add(facePanel);
				if (!dataPanels.Contains(facePanel))
					dataPanels.Add(facePanel);
				if (!contentPanel.Controls.Contains(facePanel))
					contentPanel.Controls.Add(facePanel);
				facePanel.ResumeLayout();
				++panelIdx;

				//Flavor footer
				if (i >= 0) {

					//Field checks
					bool faceHasRarity = printing.TryGetFaceField("rarity", i, out string faceRarity);
					bool faceHasFlavor = printing.TryGetFaceField("flavor", i, out string faceFlavor);
					bool faceHasArtist = printing.TryGetFaceField("artist", i, out string faceArtist);
					bool faceHasDisplayArtist = printing.TryGetFaceField("displayartist", i, out string faceDisplayArtist);

					//Generate flavor text
					if (faceHasRarity || faceHasFlavor || faceHasArtist || faceHasDisplayArtist) {

						//Y position
						textPos.Y = TOP_PAD;

						//Panel
						TrackerPanel footerPanel;
						if (panelIdx < dataPanels.Count) {
							footerPanel = dataPanels[panelIdx];
							footerPanel.SuspendLayout();
							footerPanel.Top = panelY;
							foreach (Control control in footerPanel.Controls)
								control.Dispose();
						}
						else {
							footerPanel = Utils.GenerateTrackerPanel(new Rectangle(imgBox.Right + PANEL_MARGIN, panelY, (printPanel.Left - imgBox.Right) - (PANEL_MARGIN * 2), 0));
							footerPanel.SuspendLayout();
						}

						//Draw details
						if (faceHasFlavor)
							textPos.Y += LINE_SPACING + GenerateDescription($"<i>{faceFlavor}", footerPanel, textPos, true, false, true);
						int footerHeight = 0;
						if (faceHasArtist && !faceHasDisplayArtist)
							faceDisplayArtist = $"<s|artist:{faceArtist}>{faceArtist}</s>";
						if (faceHasArtist || faceHasDisplayArtist)
							footerHeight = Math.Max(footerHeight, LINE_SPACING + GenerateDescription($"🖌 {faceDisplayArtist}", footerPanel, textPos, false));
						if (faceHasRarity)
							footerHeight = Math.Max(footerHeight, LINE_SPACING + GenerateDescription(faceRarity, footerPanel, textPos, false, true));
						textPos.Y += footerHeight;

						//Panel height
						footerPanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
						panelY += footerPanel.Height + 5;

						//Add to content
						if (!borderPanels.Contains(footerPanel))
							borderPanels.Add(footerPanel);
						if (!dataPanels.Contains(footerPanel))
							dataPanels.Add(footerPanel);
						if (!contentPanel.Controls.Contains(footerPanel))
							contentPanel.Controls.Add(footerPanel);
						footerPanel.ResumeLayout();
						++panelIdx;

					}

				}

			}

			//Base footer field checks
			bool hasRarity = printing.TryGetBaseField("rarity", out string rarity);
			bool hasFlavor = printing.TryGetBaseField("flavor", out string flavor);
			bool hasArtist = printing.TryGetBaseField("artist", out string artist);
			bool hasDisplayArtist = printing.TryGetBaseField("displayartist", out string displayArtist);

			//Generate print footer
			if (hasRarity || hasFlavor || hasArtist || hasDisplayArtist) {

				//Position
				textPos = new Point(LEFT_PAD, TOP_PAD);

				//Panel
				TrackerPanel footerPanel;
				if (panelIdx < dataPanels.Count) {
					footerPanel = dataPanels[panelIdx];
					footerPanel.SuspendLayout();
					footerPanel.Top = panelY;
					foreach (Control control in footerPanel.Controls)
						control.Dispose();
				}
				else {
					footerPanel = Utils.GenerateTrackerPanel(new Rectangle(imgBox.Right + PANEL_MARGIN, panelY, (printPanel.Left - imgBox.Right) - (PANEL_MARGIN * 2), 0));
					footerPanel.SuspendLayout();
				}

				//Draw content
				if (hasFlavor)
					textPos.Y += LINE_SPACING + GenerateDescription($"<i>{flavor}", footerPanel, textPos, true, false, true);
				int footerHeight = 0;
				if (hasArtist && !hasDisplayArtist)
					displayArtist = $"<s|artist:{artist}>{artist}</s>";
				if (hasArtist)
					footerHeight = Math.Max(footerHeight, LINE_SPACING + GenerateDescription($"🖌 {displayArtist}", footerPanel, textPos, false));
				if (hasRarity)
					footerHeight = Math.Max(footerHeight, LINE_SPACING + GenerateDescription(rarity, footerPanel, textPos, false, true));
				textPos.Y += footerHeight;

				//Panel height
				footerPanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
				panelY += footerPanel.Height + 5;

				//Add to content
				borderPanels.Add(footerPanel);
				dataPanels.Add(footerPanel);
				contentPanel.Controls.Add(footerPanel);
				footerPanel.ResumeLayout();
				++panelIdx;

			}

			//Remove unused panels
			for (int i = panelIdx; i < dataPanels.Count; ++i) {
				borderPanels.Remove(dataPanels[i]);
				contentPanel.Controls.Remove(dataPanels[i]);
				dataPanels[i].Dispose();
				dataPanels.RemoveAt(i);
				--i;
			}

			//View panel
			viewPanel.Top = panelY;

			//Color panels
			SetPanelColorsMTG(borderPanels);

		}

		#endregion

		#region YGO Layout

		#region Panel Coloring

		//Set panel color
		private void SetPanelColorsYGO(List<TrackerPanel> panels) {
			foreach (TrackerPanel panel in panels)
				panel.SetBorder(SystemColors.ControlDarkDark, 3);
		}

		#endregion

		//Data layout
		private void LayoutDataYGO() {

			//Y Position
			Point textPos = new Point(LEFT_PAD, TOP_PAD);
			Point panelPos = new Point(410, 5);
			Size panelSize = new Size(450, 0);

			//Header
			TrackerPanel headerPanel = Utils.GenerateTrackerPanel(new Rectangle(panelPos, panelSize));
			if (printing.Card.TryGetField("name", out string name))
				textPos.Y += LINE_SPACING + GenerateDescription($"<b>{name}", headerPanel, textPos, false);
			if (printing.Card.TryGetField("cardtype", out string cardtype)) {
				if (printing.Card.TryGetField("attribute", out string attribute))
					cardtype = $"{attribute} {cardtype}";
				if (printing.Card.TryGetField("property", out string property))
					cardtype = $"{property} {cardtype}";
				textPos.Y += LINE_SPACING + GenerateDescription(cardtype, headerPanel, textPos, false);
			}
			if (printing.Card.TryGetField("level", out string level)) {
				if (printing.GetField("type").ToLower().Contains("xyz"))
					textPos.Y += LINE_SPACING + GenerateDescription($"Rank {level}", headerPanel, textPos, false);
				else if (printing.GetField("type").ToLower().Contains("link"))
					textPos.Y += LINE_SPACING + GenerateDescription($"Link-{level}", headerPanel, textPos, false);
				else
					textPos.Y += LINE_SPACING + GenerateDescription($"Level {level}", headerPanel, textPos, false);
			}
			headerPanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
			panelPos.Y += headerPanel.Height + 5;
			textPos.Y = TOP_PAD;
			borderPanels.Add(headerPanel);
			dataPanels.Add(headerPanel);
			contentPanel.Controls.Add(headerPanel);

			//Pendulum text
			string oracle;
			if (printing.Card.IsMultiface) {
				TrackerPanel pendulumPanel = Utils.GenerateTrackerPanel(new Rectangle(panelPos, panelSize));
				if (printing.Card.TryGetField("pendulum", out string pendulum))
					textPos.Y += LINE_SPACING + GenerateDescription($"<b>Scale {pendulum}", pendulumPanel, textPos, false);
				if (printing.Card.TryGetFaceField("oracle", 0, out oracle))
					textPos.Y += LINE_SPACING + GenerateDescription(oracle, pendulumPanel, textPos);
				pendulumPanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
				panelPos.Y += pendulumPanel.Height + 5;
				textPos.Y = TOP_PAD;
				borderPanels.Add(pendulumPanel);
				dataPanels.Add(pendulumPanel);
				contentPanel.Controls.Add(pendulumPanel);
			}

			//Oracle text
			TrackerPanel oraclePanel = Utils.GenerateTrackerPanel(new Rectangle(panelPos, panelSize));
			if (printing.Card.TryGetField("type", out string type))
				textPos.Y += LINE_SPACING + GenerateDescription($"<b>{type}", oraclePanel, textPos, false);
			if ((printing.Card.IsMultiface && printing.Card.TryGetFaceField("oracle", 1, out oracle)) || printing.Card.TryGetField("oracle", out oracle))
				textPos.Y += LINE_SPACING + GenerateDescription(oracle, oraclePanel, textPos);
			bool hasAtk = printing.Card.TryGetField("attack", out string atk);
			bool hasDef = printing.Card.TryGetField("defense", out string def);
			if (hasAtk && hasDef)
				textPos.Y += LINE_SPACING + GenerateDescription($"<b>{atk} ATK / {def} DEF", oraclePanel, textPos, false, true);
			else if (hasAtk)
				textPos.Y += LINE_SPACING + GenerateDescription($"<b>{atk} ATK", oraclePanel, textPos, false, true);
			else if (hasDef)
				textPos.Y += LINE_SPACING + GenerateDescription($"<b>{def} DEF", oraclePanel, textPos, false, true);
			oraclePanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
			panelPos.Y += oraclePanel.Height + 5;
			borderPanels.Add(oraclePanel);
			dataPanels.Add(oraclePanel);
			contentPanel.Controls.Add(oraclePanel);

			//View panel
			viewPanel.Location = panelPos;

			//Color panels
			SetPanelColorsYGO(borderPanels);

		}

		#endregion

		#region PKMN Layout

		#region Panel Coloring

		//Color dictionary
		private static readonly Dictionary<char, Color> PKMNTypeColors = new Dictionary<char, Color> {
			{ 'c' , Color.White             },
			{ 'd' , Color.Black             },
			{ 'f' , Color.Brown             },
			{ 'g' , Color.Green             },
			{ 'l' , Color.Yellow            },
			{ 'm' , Color.Gray              },
			{ 'n' , Utils.COLOR_DARK_ORANGE },
			{ 'p' , Color.DarkMagenta       },
			{ 'r' , Color.Red               },
			{ 'w' , Color.SlateBlue         },
			{ 'y' , Color.DeepPink          },
		};

		//Set panel color
		private void SetPanelColorsPKMN(List<TrackerPanel> panels) {
			string color = printing.GetField("energy").ToLower().Replace("{", "").Replace("}", "");
			foreach (TrackerPanel panel in panels) {
				if (color.Length == 0)
					panel.SetBorder(SystemColors.ControlDarkDark, 3);
				else if (color.Length == 1 && PKMNTypeColors.ContainsKey(color[0]))
					panel.SetBorder(PKMNTypeColors[color[0]], 3);
				else if (color.Length == 2 && PKMNTypeColors.ContainsKey(color[0]) && PKMNTypeColors.ContainsKey(color[1]))
					panel.SetBorder(PKMNTypeColors[color[0]], PKMNTypeColors[color[1]], 3);
				else if (color.Length > 2)
					panel.SetBorder(Color.Yellow, 3);
				else
					panel.SetBorder(Utils.THEME.ForeColor, 1);
				panel.Refresh();
			}
		}

		#endregion

		//Data layout
		private void LayoutDataPKMN() {

			//Y Position
			Point textPos = new Point(LEFT_PAD, TOP_PAD);
			Point panelPos = new Point(410, 5);
			Size panelSize = new Size(450, 0);

			//Header box
			TrackerPanel headerPanel = Utils.GenerateTrackerPanel(new Rectangle(panelPos, panelSize));
			int titleHeight = 0;
			if (printing.Card.TryGetField("name", out string name))
				titleHeight = Math.Max(titleHeight, LINE_SPACING + GenerateDescription($"<b>{name}", headerPanel, textPos, false));
			bool hasEnergyType = printing.Card.TryGetField("energy", out string energy);
			bool hasHP = printing.Card.TryGetField("hp", out string hp);
			if (hasEnergyType && hasHP)
				titleHeight = Math.Max(titleHeight, LINE_SPACING + GenerateDescription($"<b>{hp} HP {energy}", headerPanel, textPos, false, true));
			else if (hasEnergyType)
				titleHeight = Math.Max(titleHeight, LINE_SPACING + GenerateDescription(energy, headerPanel, textPos, false, true));
			else if (hasHP)
				titleHeight = Math.Max(titleHeight, LINE_SPACING + GenerateDescription($"<b>{hp} HP", headerPanel, textPos, false, true));
			textPos.Y += titleHeight;
			if (printing.Card.TryGetField("type", out string type))
				textPos.Y += LINE_SPACING + GenerateDescription(type, headerPanel, textPos);
			if (printing.Card.TryGetField("stage", out string stage))
				textPos.Y += LINE_SPACING + GenerateDescription(stage, headerPanel, textPos);
			headerPanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
			panelPos.Y += headerPanel.Height + 5;
			textPos.Y = TOP_PAD;
			borderPanels.Add(headerPanel);
			dataPanels.Add(headerPanel);
			contentPanel.Controls.Add(headerPanel);

			//Oracle text
			if (printing.Card.TryGetField("oracle", out string oracle)) {
				TrackerPanel oraclePanel = Utils.GenerateTrackerPanel(new Rectangle(panelPos, panelSize));
				oraclePanel.Height = TOP_PAD + BOTTOM_PAD + GenerateDescription(oracle, oraclePanel, textPos, true, false, true);
				panelPos.Y += oraclePanel.Height + 5;
				borderPanels.Add(oraclePanel);
				dataPanels.Add(oraclePanel);
				contentPanel.Controls.Add(oraclePanel);
			}

			//Footer
			bool hasWeakness = printing.Card.TryGetField("weak", out string weak);
			bool hasResistance = printing.Card.TryGetField("resist", out string resist);
			bool hasRetreatCost = printing.Card.TryGetField("retreat", out string retreat);
			if (hasWeakness || hasResistance || hasRetreatCost) {
				TrackerPanel footerPanel = Utils.GenerateTrackerPanel(new Rectangle(panelPos, panelSize));
				if (hasWeakness)
					textPos.Y += LINE_SPACING + GenerateDescription($"Weakness: {weak}", footerPanel, textPos);
				if (hasResistance)
					textPos.Y += LINE_SPACING + GenerateDescription($"Resistance: {resist}", footerPanel, textPos);
				if (hasRetreatCost)
					textPos.Y += LINE_SPACING + GenerateDescription($"Retreat: {retreat}", footerPanel, textPos);
				footerPanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
				panelPos.Y += footerPanel.Height + 5;
				textPos.Y = TOP_PAD;
				borderPanels.Add(footerPanel);
				dataPanels.Add(footerPanel);
				contentPanel.Controls.Add(footerPanel);
			}

			//Flavor / Artist / Rarity
			bool hasArtist = printing.TryGetField("artist", out string artist);
			bool hasFlavor = printing.TryGetField("flavor", out string flavor);
			bool hasRarity = printing.TryGetField("rarity", out string rarity);
			if (hasArtist || hasFlavor) {
				textPos.Y = TOP_PAD;
				TrackerPanel flavorPanel = Utils.GenerateTrackerPanel(new Rectangle(panelPos, panelSize));
				flavorPanel.Height = TOP_PAD + BOTTOM_PAD + GenerateDescription($"<i>{flavor}", flavorPanel, textPos);
				flavorPanel.SuspendLayout();
				if (hasFlavor)
					textPos.Y += LINE_SPACING + GenerateDescription($"<i>{flavor}", flavorPanel, textPos, true, false, true);
				int footerHeight = 0;
				if (hasArtist)
					footerHeight = Math.Max(footerHeight, LINE_SPACING + GenerateDescription($"🖌 <s|artist:{artist}>{artist}</s>", flavorPanel, textPos, false));
				if (hasRarity)
					footerHeight = Math.Max(footerHeight, LINE_SPACING + GenerateDescription(rarity, flavorPanel, textPos, false, true));
				textPos.Y += footerHeight;
				flavorPanel.Height = textPos.Y + BOTTOM_PAD - LINE_SPACING;
				panelPos.Y += flavorPanel.Height + 5;
				borderPanels.Add(flavorPanel);
				dataPanels.Add(flavorPanel);
				contentPanel.Controls.Add(flavorPanel);
			}

			//View panel
			viewPanel.Location = panelPos;

			//Color print panel
			SetPanelColorsPKMN(borderPanels);

		}

		#endregion

		#region Owned Printing Layout

		#region Treatment Panel

		//Treatment panel
		private class DetailTreatmentPanel {

			#region Treatment Row

			//Treatment row
			private class DetailTreatmentRow {

				//Properties
				private DetailTreatmentPanel parent;
				private Location location;
				private Panel panel;
				private Label nameLabel;
				private Label countLabel;

				//Accessors
				public Location Location => location;
				public Panel Panel => panel;

				//Constructor
				public DetailTreatmentRow(DetailTreatmentPanel parent, Location location) {

					//Panel header
					this.parent = parent;
					this.location = location;
					panel = Utils.GeneratePanel(new Rectangle(5, 0, 440, 40));
					nameLabel = Utils.GenerateLabel(new Rectangle(5, 10, 270, TEXT_HEIGHT), location.Name);
					panel.Controls.Add(nameLabel);
					countLabel = Utils.GenerateLabel(new Rectangle(280, 10, 50, TEXT_HEIGHT), location.Count.ToString());
					countLabel.TextAlign = ContentAlignment.MiddleRight;
					panel.Controls.Add(countLabel);

					//Buttons
					Button incButton = Utils.GenerateButton(new Rectangle(335, 5, 30, 30), "+");
					incButton.Click += Increment;
					panel.Controls.Add(incButton);
					Button decButton = Utils.GenerateButton(new Rectangle(370, 5, 30, 30), "-");
					decButton.Click += Decrement;
					panel.Controls.Add(decButton);
					Button moveButton = Utils.GenerateButton(new Rectangle(405, 5, 30, 30), "M");
					moveButton.Click += MoveOne;
					panel.Controls.Add(moveButton);

				}

				//Update count
				public void Update() {
					nameLabel.Text = location.Name;
					countLabel.Text = location.Count.ToString();
				}

				//Count modifiers
				private void Increment(object sender, EventArgs e) => parent.IncrementLocation(location.Name);
				private void Decrement(object sender, EventArgs e) => parent.DecrementLocation(location.Name);
				private void MoveOne(object sender, EventArgs e) => parent.MoveOne(location.Name);

			}

			#endregion

			//Properties
			private Detailpage parent;
			private Treatment treatment;
			private TrackerPanel panel;
			private List<DetailTreatmentRow> rows;

			//Accessors
			public Treatment Treatment => treatment;
			public TrackerPanel Panel => panel;

			//Constructor
			public DetailTreatmentPanel(Detailpage parent, Treatment treatment) {

				//Panel header
				this.parent = parent;
				this.treatment = treatment;
				panel = Utils.GenerateTrackerPanel(new Rectangle(410, 0, 450, 0));
				panel.Controls.Add(Utils.GenerateLabel(new Rectangle(5, 10, 350, TEXT_HEIGHT), this.treatment.Name));
				Button addButton = Utils.GenerateButton(new Rectangle(450 - (BUTTON_HEIGHT + 5), 5, BUTTON_HEIGHT, BUTTON_HEIGHT), "+");
				addButton.Click += AddToTreatment;
				panel.Controls.Add(addButton);

				//Rows
				int yPosRow = BUTTON_HEIGHT + 10;
				rows = new List<DetailTreatmentRow>();
				foreach (Location location in this.treatment.Locations) {
					DetailTreatmentRow row = new DetailTreatmentRow(this, location);
					row.Panel.Location = new Point(5, yPosRow);
					yPosRow += row.Panel.Height + 5;
					rows.Add(row);
					panel.Controls.Add(row.Panel);
				}

				//Panel height
				panel.Height = yPosRow;

			}

			//Update content
			public void Update() {

				//Remove locations that no longer exist
				for (int i = 0; i < rows.Count; ++i) {
					if (!treatment.Locations.Contains(rows[i].Location)) {
						rows[i].Panel.Dispose();
						rows.RemoveAt(i);
					}
				}

				//Update order
				for (int i = 0; i < treatment.Locations.Count; ++i) {
					if (i == rows.Count || !rows.Select(r => r.Location).Contains(treatment.Locations[i])) {
						rows.Insert(i, new DetailTreatmentRow(this, treatment.Locations[i]));
						panel.Controls.Add(rows[i].Panel);
					}
					else if (rows[i].Location != treatment.Locations[i]) {
						int index = rows.Select(r => r.Location).ToList().IndexOf(treatment.Locations[i]);
						DetailTreatmentRow row = rows[i];
						rows[i] = rows[index];
						rows[index] = row;
					}
				}

				//Positions
				int yPosRow = BUTTON_HEIGHT + 10;
				foreach (DetailTreatmentRow row in rows) {
					row.Update();
					row.Panel.Location = new Point(5, yPosRow);
					yPosRow += row.Panel.Height + 5;
				}
				panel.Height = yPosRow;

			}

			//Count modifiers
			private void AddToTreatment(object sender, EventArgs e) => parent.AddToTreatment(treatment);
			public void IncrementLocation(string location) => parent.IncrementLocation(treatment, location);
			public void DecrementLocation(string location) => parent.DecrementLocation(treatment, location);
			public void MoveOne(string fromLocation) => parent.MoveOne(treatment, fromLocation);

		}

		#endregion

		#region Count Modifiers

		//Count modifiers
		public void AddToTreatment(Treatment treatment) {
			if (string.IsNullOrEmpty(moveToBox.Text))
				return;
			treatment.Increment(moveToBox.Text);
			UpdateOwnedPrintings();
		}
		public void IncrementLocation(Treatment treatment, string location) {
			treatment.Increment(location);
			UpdateOwnedPrintings();
		}
		public void DecrementLocation(Treatment treatment, string location) {
			if (treatment.Decrement(location))
				UpdateOwnedPrintings();
		}
		public void MoveOne(Treatment treatment, string fromLocation) {
			if (!string.IsNullOrEmpty(moveToBox.Text) && treatment.MoveOne(fromLocation, moveToBox.Text))
				UpdateOwnedPrintings();
		}

		#endregion

		//Owned prints
		private void LayoutOwnedPrintings() {

			//Position
			int yPos = 5;

			//Move to
			TrackerPanel moveToPanel = Utils.GenerateTrackerPanel(new Rectangle(410, yPos, 450, BUTTON_HEIGHT + 10));
			int width = Utils.MeasureWidth("Move to");
			moveToPanel.Controls.Add(Utils.GenerateLabel(new Rectangle(5, 10, width, TEXT_HEIGHT), "Move to"));
			moveToBox = Utils.GenerateComboBox(new Rectangle(width + 10, 5, 450 - (width + 15), BUTTON_HEIGHT), ComboBoxStyle.DropDown, true);
			moveToBox.Items.AddRange(TrackerForm.Catalog.Printings.SelectMany(p => p.Treatments).SelectMany(t => t.Locations).Select(l => l.Name).Distinct().ToArray());
			moveToPanel.Controls.Add(moveToBox);
			yPos += moveToPanel.Height + 5;
			borderPanels.Add(moveToPanel);
			dataPanels.Add(moveToPanel);
			contentPanel.Controls.Add(moveToPanel);

			//Loop treatments
			foreach (Treatment treatment in printing.Treatments) {
				DetailTreatmentPanel panel = new DetailTreatmentPanel(this, treatment);
				panel.Panel.Location = new Point(410, yPos);
				yPos += panel.Panel.Height + 5;
				treatmentPanels.Add(panel);
				borderPanels.Add(panel.Panel);
				dataPanels.Add(panel.Panel);
				contentPanel.Controls.Add(panel.Panel);
			}

			//Add treatment(s)
			TrackerPanel addTreatmentPanel = Utils.GenerateTrackerPanel(new Rectangle(410, yPos, 450, BUTTON_HEIGHT + 10));
			width = 430;
			newTreatmentBox1 = Utils.GenerateTextBox(new Rectangle(5, 5, width / 3, BUTTON_HEIGHT), NewTreatmentText1);
			newTreatmentBox2 = Utils.GenerateTextBox(new Rectangle((width / 3) + 10, 5, width / 3, BUTTON_HEIGHT), NewTreatmentText2);
			addTreatmentPanel.Controls.Add(newTreatmentBox1);
			addTreatmentPanel.Controls.Add(newTreatmentBox2);
			Button addTreatmentButton = Utils.GenerateButton(new Rectangle(((width / 3) * 2) + 15, 5, width / 3, BUTTON_HEIGHT), "Add Treatment(s)");
			addTreatmentButton.Click += AddTreatments;
			addTreatmentPanel.Controls.Add(addTreatmentButton);
			yPos += addTreatmentPanel.Height + 5;
			borderPanels.Add(addTreatmentPanel);
			dataPanels.Add(addTreatmentPanel);
			contentPanel.Controls.Add(addTreatmentPanel);

			//View panel
			viewPanel.Top = yPos;

			//Panel colors
			if (TrackerForm.Catalog.Game == Game.MTG)
				SetPanelColorsMTG(borderPanels);
			else if (TrackerForm.Catalog.Game == Game.YGO)
				SetPanelColorsYGO(borderPanels);
			else if (TrackerForm.Catalog.Game == Game.PKMN)
				SetPanelColorsPKMN(borderPanels);

		}

		//Update panel positions
		private void UpdateOwnedPrintings() {
			if (treatmentPanels.Count == 0)
				return;
			int yPos = treatmentPanels[0].Panel.Location.Y;
			foreach (DetailTreatmentPanel panel in treatmentPanels) {
				panel.Update();
				panel.Panel.Location = new Point(viewPanel.Location.X, yPos);
				yPos += panel.Panel.Height + 5;
			}
			viewPanel.Location = new Point(viewPanel.Location.X, yPos);
			string location = moveToBox.Text;
			moveToBox.Items.Clear();
			moveToBox.Items.AddRange(TrackerForm.Catalog.Printings.SelectMany(p => p.Treatments).SelectMany(t => t.Locations).Select(l => l.Name).Distinct().ToArray());
			moveToBox.Text = location;
		}

		#endregion

		#region Tooltips / Cardtips

		//Show tooltip window relative to given control with given text
		public void ShowTooltip(Control control, string text) {
			Panel ttPanel = control == tooltipPanel ? nestedTooltipPanel : tooltipPanel;
			ttPanel.Left = control.Left + ((control.Width - ttPanel.Width) / 2);
			if (control != tooltipPanel)
				ttPanel.Left += control.Parent.Left;
			ttPanel.Top = control.Bottom + PANEL_MARGIN;
			if (control != tooltipPanel)
				ttPanel.Top += control.Parent.Top;
			ttPanel.Show();
			ttPanel.BringToFront();
			ttPanel.Controls.Clear();
			int height = GenerateDescription(text, ttPanel, new Point(LEFT_PAD, TOP_PAD));
			ttPanel.Height = height + TOP_PAD + BOTTOM_PAD;
		}

		//Show searchtip text
		public void ShowSearchtip(Control control, string text) {
			searchTip.Width = Utils.MeasureWidth(text);
			searchTip.Text = text.Replace("&", "&&");
			searchTip.Left = control.Left + ((control.Width - searchTip.Width) / 2) + control.Parent.Left;
			searchTip.Top = control.Top - (searchTip.Height + PANEL_MARGIN) + control.Parent.Top;
			searchTip.Show();
			searchTip.BringToFront();
		}

		//Show tooltip window relative to given control with given text
		public void ShowCardtip(Control control, string printid, bool showAllSides = false) {

			//Get modifier
			char mod = ' ';
			if (printid[printid.Length - 2] == '-') {
				mod = printid.ToLower()[printid.Length - 1];
				printid = printid.Substring(0, printid.Length - 2);
			}

			//Load printing
			Printing print = TrackerForm.Catalog.Printings.FirstOrDefault(p => p.GetField("printid").Equals(printid));
			if (print != null) {

				//Negate show all sides if less than two arts
				if (mod == 'd')
					showAllSides = true;
				if (print.ImagePaths.Count < 2)
					showAllSides = false;

				//Sideways cards
				if (mod == 's') {
					cardtipBox.Size = new Size(CARDTIP_HEIGHT, CARDTIP_WIDTH);
					if (showAllSides)
						cardtipBox2.Size = new Size(CARDTIP_HEIGHT, CARDTIP_WIDTH);
				}
				else {
					cardtipBox.Size = new Size(CARDTIP_WIDTH, CARDTIP_HEIGHT);
					if (showAllSides)
						cardtipBox2.Size = new Size(CARDTIP_WIDTH, CARDTIP_HEIGHT);
				}

				//Position
				cardtipBox.Left = control.Left + ((control.Width - cardtipBox.Width) / 2);
				if (control != tooltipPanel && control != nestedTooltipPanel)
					cardtipBox.Left += control.Parent.Left;
				cardtipBox.Top = control.Bottom + PANEL_MARGIN;
				if (control != tooltipPanel && control != nestedTooltipPanel)
					cardtipBox.Top += control.Parent.Top;
				if (showAllSides) {
					cardtipBox.Left -= cardtipBox.Width / 2;
					cardtipBox2.Left = cardtipBox.Right;
					cardtipBox2.Top = cardtipBox.Top;
				}

				//Show
				cardtipBox.Show();
				cardtipBox.BringToFront();
				if (showAllSides) {
					cardtipBox2.Show();
					cardtipBox2.BringToFront();
				}

				//Load image
				if (!showAllSides)
					Utils.TryLoadCardImage(cardtipBox, print.GetImagePath(mod == 'b' ? 1 : 0), TrackerForm.Catalog.Game);
				else {
					Utils.TryLoadCardImage(cardtipBox, print.GetImagePath(0), TrackerForm.Catalog.Game);
					Utils.TryLoadCardImage(cardtipBox2, print.GetImagePath(1), TrackerForm.Catalog.Game);
				}

				//Rotation
				if (mod == 'u') {
					cardtipBox.Image.RotateFlip(RotateFlipType.Rotate180FlipNone);
					if (showAllSides)
						cardtipBox2.Image.RotateFlip(RotateFlipType.Rotate180FlipNone);
				}
				if (mod == 's') {
					cardtipBox.Image.RotateFlip(RotateFlipType.Rotate90FlipNone);
					if (showAllSides)
						cardtipBox2.Image.RotateFlip(RotateFlipType.Rotate90FlipNone);
				}

			}

		}

		//Show tooltip window relative to given control with given text
		public void LoadCardtip(string printid) {
			if (printid[printid.Length - 2] == '-')
				printid = printid.Substring(0, printid.Length - 2);
			Printing print = TrackerForm.Catalog.Printings.FirstOrDefault(p => p.GetField("printid").Equals(printid));
			if (print == null)
				return;
			for (int i = refIndex + 1; i < refPrints.Count; ++i) {
				refPrints.RemoveAt(i);
				--i;
			}
			refPrints[refIndex] = printing;
			refPrints.Add(print);
			++refIndex;
			SetPrinting(print);
		}

		//Hide
		public void HideTooltip() {
			tooltipPanel.Hide();
			nestedTooltipPanel.Hide();
		}
		public void HideSearchtip() => searchTip.Hide();
		public void HideCardtip() {
			cardtipBox.Hide();
			cardtipBox2.Hide();
		}

		#endregion

		#region Description Generators

		#region Description Object Classes

		//Formatting settings
		private struct FormatSettings {
			public string tooltip;
			public string nestedTooltip;
			public string printid;
			public string searchString;
			public FontStyle style;
			public Color? color;
			public bool rightAlign;
			public bool smallText;
			public int id;
		}

		//Description object class
		private abstract class DescriptionObject {
			public abstract int GetWidth();
			public abstract bool IsRightAligned();
			public abstract Point GenerateControl(Detailpage parent, Panel panel, Point location, bool rightAlign = false);
		}

		//Description text
		private class DescriptionText : DescriptionObject {

			//Properties
			public string text;
			public FormatSettings settings;
			public DescriptionText(string text, FormatSettings settings) {
				this.text = text;
				this.settings = settings;
			}

			//Measure text
			public override int GetWidth() => Utils.MeasureWidth(text, new Font(settings.smallText ? Utils.FONT_SMALL : Utils.FONT_DEFAULT, settings.style));
			public override bool IsRightAligned() => settings.rightAlign;

			//Generate
			public override Point GenerateControl(Detailpage parent, Panel panel, Point location, bool rightAlign = false) {

				//Width
				int width = GetWidth();

				//Alignment
				if (rightAlign)
					location.X -= width;

				//Font styles
				if (settings.tooltip == null || TrackerForm.COLOR_NESTED_LINKS) {
					if (settings.printid != null || settings.searchString != null)
						settings.style |= FontStyle.Underline;
					if (settings.printid != null)
						settings.color = Utils.THEME.TextCardtip;
					else if (settings.searchString != null)
						settings.color = Utils.THEME.TextSearchLink;
				}

				//Generate label
				Label label;
				if (!settings.smallText)
					label = Utils.GenerateLabel(new Rectangle(location, new Size(width, TEXT_HEIGHT)), text, new Font(Utils.FONT_DEFAULT, settings.style), settings.color);
				else
					label = Utils.GenerateLabel(new Rectangle(location.AddY(SMALLTEXT_Y_OFFSET), new Size(width, TEXT_HEIGHT_SMALL)), text, new Font(Utils.FONT_SMALL, settings.style), settings.color);

				//Generate tips
				if (settings.tooltip != null)
					parent.Tooltips.Add(new Tooltip(parent, label, settings.tooltip));
				if (settings.nestedTooltip != null)
					parent.Tooltips.Add(new Tooltip(parent, label, settings.nestedTooltip, settings.tooltip != null));
				if (settings.printid != null)
					parent.Cardtips.Add(new Cardtip(parent, label, settings.printid, settings.nestedTooltip != null ? 2 : (settings.tooltip != null ? 1 : 0)));
				else if (settings.searchString != null)
					parent.SearchLinks.Add(new SearchLink(parent, label, settings.searchString));

				//Dotted underline for tooltips
				if (settings.tooltip != null) {
					DottedUnderline underline = Utils.GenerateUnderline(label);
					panel.Controls.Add(underline);
				}

				//Add control and return
				panel.Controls.Add(label);
				if (rightAlign)
					return location;
				location.X += width;
				return location;

			}

		}

		//Description symbol
		private class DescriptionSymbol : DescriptionObject {

			//Properties
			public Symbol symbol;
			public string text;
			public FormatSettings settings;
			public DescriptionSymbol(string text, FormatSettings settings) {
				this.text = text;
				this.settings = settings;
				symbol = TrackerForm.Catalog.Symbols.FirstOrDefault(s => s.Text.Equals(text));
			}

			//Symbol width
			public override int GetWidth() {
				if (symbol == null)
					return Utils.MeasureWidth(text);
				return (int)(symbol.Aspect * TEXT_HEIGHT);
			}
			public override bool IsRightAligned() => settings.rightAlign;

			//Generate
			public override Point GenerateControl(Detailpage parent, Panel panel, Point location, bool rightAlign = false) {
				if (rightAlign)
					location.X -= GetWidth();
				if (symbol == null) {
					Label label = Utils.GenerateLabel(new Rectangle(location, new Size(GetWidth(), TEXT_HEIGHT)), text);
					label.ForeColor = Color.Black;
					label.BackColor = Color.White;
					panel.Controls.Add(label);
					location.X += GetWidth();
					return location;
				}
				PictureBox imgBox = Utils.GeneratePictureBox(new Rectangle(location.Add(new Point(1, 1)), new Size(GetWidth() - 2, TEXT_HEIGHT - 2)));
				Utils.TryLoadImage(imgBox, symbol.ImgPath);
				panel.Controls.Add(imgBox);
				if (rightAlign)
					return location;
				location.X += GetWidth();
				return location;
			}

		}

		//Description symbol
		private class DescriptionDivider {

			//Properties
			public int width;
			public DescriptionDivider(int width) => this.width = width;

			//Generate
			public TrackerPanel GenerateControl(Detailpage parent, Panel panel, Point location) {
				location.X = (panel.Width / 2) - (width / 2);
				TrackerPanel divider = Utils.GenerateTrackerPanel(new Rectangle(location, new Size(width, 2)));
				panel.Controls.Add(divider);
				return divider;
			}

		}

		//Description group
		private class DescriptionGroup {

			//Properties
			public List<DescriptionObject> objects;
			public DescriptionGroup() {
				objects = new List<DescriptionObject>();
			}

			//Utils
			public void Add(DescriptionObject obj) => objects.Add(obj);
			public void Clean() {
				for (int i = 0; i < objects.Count - 1; ++i) {
					if (objects[i] is DescriptionText t1 && objects[i + 1] is DescriptionText t2 && t1.settings.id == t2.settings.id) {
						t1.text += t2.text;
						objects.RemoveAt(i + 1);
					}
				}
			}

			//Get combined width of objects
			public int GetWidth() {
				int width = 0;
				foreach (DescriptionObject obj in objects)
					width += obj.GetWidth();
				return width;
			}

			//Merge another group into this one, clearing whitespace at group start and merging strings with the same settings
			public void Merge(DescriptionGroup group) {
				if (group.objects.Count == 0)
					return;
				if (objects.Count == 0) {
					for (int i = 0; i < group.objects.Count; ++i) {
						if (group.objects[i] is DescriptionText t) {
							if (string.IsNullOrWhiteSpace(t.text))
								continue;
							while (t.text.StartsWith(" "))
								t.text = t.text.Substring(1);
							for (int j = i; j < group.objects.Count; ++j)
								objects.Add(group.objects[j]);
							break;
						}
						else {
							for (int j = i; j < group.objects.Count; ++j)
								objects.Add(group.objects[j]);
							break;
						}
					}
				}
				else {
					if (objects.Last() is DescriptionText t1 && group.objects.First() is DescriptionText t2 && t1.settings.id == t2.settings.id) {
						t1.text += t2.text;
						for (int i = 1; i < group.objects.Count; ++i)
							objects.Add(group.objects[i]);
					}
					else {
						foreach (DescriptionObject obj in group.objects)
							objects.Add(obj);
					}
				}
			}

			//Generate all controls
			public void GenerateControls(Detailpage parent, Panel panel, Point lLocation, bool rightAlign = false) {
				Point rLocation = new Point(panel.Width - lLocation.X, lLocation.Y);
				for (int i = 0; i < objects.Count; ++i)
					if (!rightAlign && !objects[i].IsRightAligned())
						lLocation = objects[i].GenerateControl(parent, panel, lLocation);
				for (int i = objects.Count - 1; i >= 0; --i)
					if (rightAlign || objects[i].IsRightAligned())
						rLocation = objects[i].GenerateControl(parent, panel, rLocation, true);
			}

		}

		#endregion

		//Process formatting marker
		private FormatSettings ProcessFormatMarker(string text, FormatSettings settings) {
			if (string.IsNullOrWhiteSpace(text))
				return settings;
			string[] splits = text.Split(new string[] { "|" }, 2, StringSplitOptions.None);
			if (splits.Length == 1) {
				if (splits[0].ToLower().Equals("b"))
					settings.style |= FontStyle.Bold;
				else if (splits[0].ToLower().Equals("/b"))
					settings.style &= ~FontStyle.Bold;
				else if (splits[0].ToLower().Equals("i"))
					settings.style |= FontStyle.Italic;
				else if (splits[0].ToLower().Equals("/i"))
					settings.style &= ~FontStyle.Italic;
				else if (splits[0].ToLower().Equals("u"))
					settings.style |= FontStyle.Underline;
				else if (splits[0].ToLower().Equals("/u"))
					settings.style &= ~FontStyle.Underline;
				else if (splits[0].ToLower().Equals("/c"))
					settings.color = null;
				else if (splits[0].ToLower().Equals("/tt")) {
					if (settings.nestedTooltip != null)
						settings.nestedTooltip = null;
					else
						settings.tooltip = null;
				}
				else if (splits[0].ToLower().Equals("/ct"))
					settings.printid = null;
				else if (splits[0].ToLower().Equals("/s"))
					settings.searchString = null;
				else if (splits[0].ToLower().Equals("al"))
					settings.rightAlign = false;
				else if (splits[0].ToLower().Equals("ar"))
					settings.rightAlign = true;
				else if (splits[0].ToLower().Equals("small"))
					settings.smallText = true;
				else if (splits[0].ToLower().Equals("/small"))
					settings.smallText = false;
			}
			else if (splits.Length == 2) {
				if (splits[0].ToLower().Equals("c")) {
					Color? color = Utils.GetColorFromString(splits[1]);
					if (color != null)
						settings.color = color;
				}
				else if (splits[0].ToLower().Equals("tt")) {
					if (settings.tooltip != null)
						settings.nestedTooltip = splits[1].Replace('[', '<').Replace(']', '>');
					else
						settings.tooltip = splits[1].Replace('[', '<').Replace(']', '>');
				}
				else if (splits[0].ToLower().Equals("ct"))
					settings.printid = splits[1];
				else if (splits[0].ToLower().Equals("s"))
					settings.searchString = splits[1];
			}
			return settings;
		}

		//Generate description text in panel at location. Returns total height of the description field
		private int GenerateDescription(string description, Panel panel, Point location, bool allowLineBreaks = true, bool rightAlign = false, bool reduceLineSpacing = false) {

			//Remove line breaks
			if (!allowLineBreaks)
				description = description.Replace("\r\n", "");

			//Return if nothing to display
			if (string.IsNullOrWhiteSpace(description))
				return 0;

			//Max two linebreaks in a row
			while (description.Contains("\r\n\r\n\r\n"))
				description = description.Replace("\r\n\r\n\r\n", "\r\n\r\n");

			//Starting height
			int startHeight = location.Y;

			//Format settings
			FormatSettings settings = new FormatSettings();

			//Loop blocks
			int curIdx, searchIdx;
			bool firstBlock = true, firstLine = true;
			foreach (string block in Utils.SplitString(description, "\r\n\r\n")) {

				//Spacing
				if (firstBlock)
					firstBlock = false;
				else {
					firstLine = true;
					location.Y += reduceLineSpacing ? LINE_SPACING : BLOCK_SPACING;
				}

				//Loop lines
				bool forceLineSpacing = false;
				foreach (string line in Utils.SplitString(block, "\r\n")) {

					//Get text
					string text = line;

					//Clear whitespace
					if (string.IsNullOrWhiteSpace(line))
						continue;
					while (text.StartsWith(" "))
						text = text.Substring(1);
					while (text.EndsWith(" "))
						text = text.Substring(0, text.Length - 1);

					//Spacing
					if (firstLine)
						firstLine = false;
					else
						location.Y += reduceLineSpacing ? 0 : LINE_SPACING;
					if (reduceLineSpacing && forceLineSpacing) {
						location.Y += LINE_SPACING;
						forceLineSpacing = false;
					}

					//Detect dividers
					if (text.Equals("——")) {
						if (!firstLine && reduceLineSpacing) {
							location.Y += LINE_SPACING;
							forceLineSpacing = true;
						}
						DescriptionDivider divider = new DescriptionDivider(panel.Width - (LEFT_PAD * 2));
						borderPanels.Add(divider.GenerateControl(this, panel, location));
						continue;
					}

					//Break line into words
					curIdx = 0;
					bool objectFound = false;
					List<DescriptionGroup> groups = new List<DescriptionGroup>();
					DescriptionGroup group = new DescriptionGroup();
					while (curIdx < text.Length) {

						//Add symbols
						if (text[curIdx] == '{') {
							objectFound = true;
							searchIdx = text.IndexOf('}', curIdx);
							if (searchIdx >= 0) {
								group.Add(new DescriptionSymbol(text.Substring(curIdx, searchIdx + 1 - curIdx), settings));
								curIdx = searchIdx + 1;
							}
							else
								group.Add(new DescriptionText("{", settings));
						}

						//Process format markers
						else if (text[curIdx] == '<') {
							searchIdx = text.IndexOf('>', curIdx);
							if (searchIdx >= 0) {
								settings = ProcessFormatMarker(text.Substring(curIdx + 1, searchIdx - 1 - curIdx), settings);
								++settings.id;
								curIdx = searchIdx + 1;
							}
							else
								group.Add(new DescriptionText("<", settings));
						}

						//Process text
						else if (text[curIdx] != ' ') {
							objectFound = true;
							int searchStartIdx = curIdx;
							while (true) {
								searchIdx = text.IndexOfAny(new char[] { '{', '<', ' ' }, searchStartIdx);
								if (searchIdx < 0) {
									searchIdx = text.Length;
									break;
								}
								if ((text[searchIdx] == '{' || text[searchIdx] == '<') && (searchIdx == 0 || text[searchIdx - 1] != '\\'))
									break;
								if (text[searchIdx] == ' ')
									break;
								searchStartIdx = searchIdx + 1;
							}
							group.Add(new DescriptionText(text.Substring(curIdx, searchIdx - curIdx).Replace("\\{", "{").Replace("\\<", "<"), settings));
							curIdx = searchIdx;
						}

						//Process spaces
						else {
							if (objectFound) {
								group.Clean();
								groups.Add(group);
								group = new DescriptionGroup();
								objectFound = false;
							}
							else {
								group.Add(new DescriptionText(" ", settings));
								++curIdx;
							}
						}

					}
					group.Clean();
					groups.Add(group);

					//Generate controls
					curIdx = 0;
					int maxWidth = panel.Width - (location.X + 5);
					int indent = 0;
					group = new DescriptionGroup();
					for (int i = 0; i < groups.Count; ++i) {
						if (group.objects.Count == 0 || group.GetWidth() + groups[i].GetWidth() <= maxWidth - indent || !allowLineBreaks)
							group.Merge(groups[i]);
						else {
							group.GenerateControls(this, panel, location.AddX(indent), rightAlign);
							location.Y += TEXT_HEIGHT;
							if (text.StartsWith("• "))
								indent = Utils.MeasureWidth("• ");
							else if (text.StartsWith("● "))
								indent = Utils.MeasureWidth("● ");
							group = new DescriptionGroup();
							group.Merge(groups[i]);
						}
					}
					group.GenerateControls(this, panel, location.AddX(indent), rightAlign);
					location.Y += TEXT_HEIGHT;

				}

			}

			//Return height
			return location.Y - startHeight;

		}

		#endregion

	}

}
