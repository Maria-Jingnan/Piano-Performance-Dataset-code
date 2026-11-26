import matplotlib as mpl
import matplotlib.pyplot as plt
import matplotlib.ticker as mticker
import pandas as pd
from PIL import Image

# Format setting
mpl.rcParams.update({
    "font.family": "cmr10",
    "font.serif": ["Computer Modern Roman"],
    "axes.unicode_minus": False,  
    "axes.formatter.use_mathtext": True, 
})
# Load csv: The hit coordinate file generated from Unity eye tracking scene. The example here are from sub-04 and sub-03.
# These two csv files are in the github repo.

# Read sub-04 hit.csv
df1 = pd.read_csv(r"") # Path where the csv is saved.
# Adjust the postition
df1["v"] += 0.30
df1["u"] -= 0.15

# Read sub-03 hit.csv
df2 = pd.read_csv("")
df2["v"] += 0.30

eye_gaze_AT = df1[df1["eye"] == "average"]
eye_gaze_AS = df2[df2["eye"] == "average"]

# The piano image, also provided in the github repo
piano_img = Image.open("") # Path where the image is stored.

fig, axes = plt.subplots(1, 2, figsize=(28, 12), sharex=True, sharey=True)

# First subplot
axes[0].imshow(piano_img, extent=[0, 1, 0, 1], origin='upper') #(left, right, bottom, top)
sc1=axes[0].scatter(
    eye_gaze_AT["u"], eye_gaze_AT["v"],
    c=eye_gaze_AT["timestamp"],
    cmap="viridis",
    alpha=0.7,
    s=30,
    edgecolor=None
)

axes[0].set_xlabel("Texture Coordinate U (X)", fontsize=60)
axes[0].set_ylabel("Texture Coordinate V (Y)", fontsize=60)
axes[0].tick_params(axis='both', which='major', labelsize=45)
axes[0].set_xticklabels(axes[0].get_xticklabels(), rotation=45, fontsize=45)
axes[0].xaxis.set_major_formatter(mticker.FormatStrFormatter('%.1f'))
axes[0].grid(False)


# Second subplot
axes[1].imshow(piano_img, extent=[0, 1, 0, 1], origin='upper') #(left, right, bottom, top)
sc1=axes[1].scatter(
    eye_gaze_AS["u"], eye_gaze_AS["v"],
    c=eye_gaze_AS["timestamp"],
    cmap="viridis",
    alpha=0.7,
    s=30,
    edgecolor=None
)

axes[1].set_xlabel("Texture Coordinate U (X)", fontsize=60)
axes[1].set_ylabel=None
axes[1].tick_params(axis='both', which='major', labelsize=45)
axes[1].set_xticks(axes[1].get_xticks())  
axes[1].set_xticklabels(axes[1].get_xticklabels(), rotation=45, fontsize=45)
axes[1].xaxis.set_major_formatter(mticker.FormatStrFormatter('%.1f'))
axes[1].grid(False)

plt.tight_layout()
plt.show()