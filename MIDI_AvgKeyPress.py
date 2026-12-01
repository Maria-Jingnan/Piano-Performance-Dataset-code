import matplotlib as mpl
from pathlib import Path
import re
import numpy as np
import pandas as pd
import seaborn as sns
import matplotlib.pyplot as plt
import matplotlib.ticker as mticker

mpl.rcParams.update({
	"font.family": "cmr10",
	"font.serif": ["Computer Modern Roman"],
	"axes.unicode_minus": False,  
	"axes.formatter.use_mathtext": True, 
})

# Matplotlib styling
sns.set_theme(style="whitegrid", context="talk")

# File path: put the path that stores participants.tsv, Musical_experience.tsv
BIDS_ROOT = Path()
participants_path = Path()
musical_experience_path =Path() 

# Read files and merge on participant_id
participants_df = pd.read_csv(participants_path, sep="\t")
musical_experience_df = pd.read_csv(musical_experience_path, sep="\t")

df_exp = pd.merge(participants_df, musical_experience_df, on="participant_id")

for col in ["age", "start_age", "avg_practice_hours"]:
    df_exp[col] = pd.to_numeric(df_exp[col], errors="coerce")

df_exp = df_exp.dropna(subset=["age", "start_age", "avg_practice_hours"]).copy()

# Calculate years of experience and accumulate practice hours
df_exp["Experience_years"] = df_exp["age"] - df_exp["start_age"]
df_exp["Practice_Hours"] = df_exp["avg_practice_hours"] * 52 * df_exp["Experience_years"]

# Read events files and apply Z-score filtering

results = []
raw_points = []

total_original_count = 0
total_removed_points = 0
total_filtered_count = 0

for events_file in sorted(
	BIDS_ROOT.rglob("sub-*_task-*_events.tsv")
):

	if "motion" not in [
		part.lower() for part in events_file.parts
	]:
		continue

	match = re.match(
		r"(sub-[^_]+)_task-(.+?)_events$",
		events_file.stem
	)

	if match is None:
		continue

	participant_id = match.group(1)
	task = match.group(2)

	events = pd.read_csv(events_file, sep="\t")

	if "duration" not in events.columns:
		continue

	events["duration"] = pd.to_numeric(
		events["duration"], errors="coerce"
	)

	events = events.dropna(subset=["duration"])

	if events.empty:
		continue

	# Extract individual key-press durations
	durations = events["duration"].to_numpy()

	# Original number of key presses
	original_count = len(durations)

	# Apply Z-score filtering (|Z| <= 4)
	if original_count > 0:

		std_original = np.std(durations)

		if std_original > 0:
			z_scores = (
				durations - np.mean(durations)
			) / std_original

			keep_mask = np.abs(z_scores) <= 4

		else:
			# Retain all values if there is no variation
			keep_mask = np.ones(
				original_count, dtype=bool
			)

		filtered_count = np.sum(keep_mask)
		removed_points = original_count - filtered_count

		total_original_count += original_count
		total_removed_points += removed_points
		total_filtered_count += filtered_count

		# Retain filtered durations only
		durations = durations[keep_mask]

		if len(durations) > 0:
			avg_duration = np.mean(durations)
			std_duration = np.std(durations)
		else:
			avg_duration = 0
			std_duration = 0

	else:
		continue

	# Store participant-level statistics
	results.append({
		"participant_id": participant_id,
		"task": task,
		"MeanDuration": avg_duration,
		"StdDuration": std_duration,
		"OriginalCount": original_count,
		"FilteredCount": filtered_count,
		"RemovedPoints": removed_points
	})

	# Store filtered individual durations for raw data points
	for duration in durations:
		raw_points.append({
			"participant_id": participant_id,
			"task": task,
			"Duration": duration
		})



duration_df = pd.DataFrame(results)
raw_points_df = pd.DataFrame(raw_points)

if duration_df.empty:
	raise ValueError("No valid events files were found.")

# Print overall filtering statistics
if total_original_count > 0:
	removed_pct = (
		total_removed_points / total_original_count
	) * 100

	print("\nZ-score filtering statistics")
	print(f"Original key presses: {total_original_count}")
	print(f"Removed key presses: {total_removed_points}")
	print(f"Retained key presses: {total_filtered_count}")
	print(f"Removal percentage: {removed_pct:.2f}%")


# Merge with practice hours

df = pd.merge(
	duration_df,
	df_exp[
		["participant_id", "Experience_years", "Practice_Hours"]
	],
	on="participant_id",
	how="left"
)

raw_points_df = pd.merge(
	raw_points_df,
	df_exp[["participant_id", "Practice_Hours"]],
	on="participant_id",
	how="left"
)

df = df.dropna(subset=["Practice_Hours"]).copy()

raw_points_df = raw_points_df.dropna(
	subset=["Practice_Hours"]
).copy()

# Sort participants by practice hours
df_sorted = df.sort_values(
	by="Practice_Hours",
	ascending=True
).reset_index(drop=True)

participant_order = (
	df_sorted.drop_duplicates("participant_id")
	.sort_values("Practice_Hours")["participant_id"]
	.tolist()
)

# Plot
sns.set_style("white")

tasks = sorted(df_sorted["task"].unique())

for task in tasks:

	task_df = df_sorted[
		df_sorted["task"] == task
	].copy()

	task_raw = raw_points_df[
		raw_points_df["task"] == task
	].copy()

	task_df = task_df.sort_values(
		by="Practice_Hours"
	)

	task_order = task_df["participant_id"].tolist()

	fig, ax = plt.subplots(figsize=(20, 12))

	# Bar plot: mean filtered key-press duration
	sns.barplot(
		data=task_df,
		x="participant_id",
		y="MeanDuration",
		order=task_order,
		color="grey",
		errorbar=None,
		ax=ax
	)

	# Raw filtered individual key-press durations
	sns.stripplot(
		data=task_raw,
		x="participant_id",
		y="Duration",
		order=task_order,
		color="green",
		size=4,
		jitter=0.25,
		alpha=0.3,
		ax=ax,
		zorder=3
	)

	# Add standard deviation error bars
	for i, bar in enumerate(ax.patches):

		height = bar.get_height()
		x = bar.get_x() + bar.get_width() / 2

		std = task_df["StdDuration"].iloc[i]

		if pd.notna(std):
			ax.errorbar(
				x,
				height,
				yerr=std,
				fmt="none",
				ecolor="black",
				elinewidth=1.5,
				capsize=5,
				capthick=1.5,
				zorder=5
			)

	# Formatting
	ax.set_xlabel(
		"Participant",
		fontsize=60,
		labelpad=40
	)

	ax.set_ylabel(
		"Average Key Press Duration (s)",
		fontsize=60,
		labelpad=40
	)

	ax.set_ylim(-0.1, 4.0)
	ax.set_yticks([i * 0.5 for i in range(9)])

	ax.set_xticklabels(
		ax.get_xticklabels(),
		rotation=90,
		fontsize=55
	)

	ax.tick_params(axis="y", labelsize=55)

	ax.yaxis.set_major_formatter(
		mticker.FormatStrFormatter("%.1f")
	)

	ax.set_title(task, fontsize=60, pad=30)

	plt.tight_layout()

	

	plt.show()
	


