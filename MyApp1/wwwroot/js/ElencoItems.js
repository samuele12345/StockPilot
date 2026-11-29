var currentId
var currentRow
const tbody = document.querySelector(".tbody")
const noItems = document.querySelector(".noItems")
var html = ""
var inp = document.querySelector(".inp")

getItems("")

var deleteModal = new bootstrap.Modal(
    document.querySelector("#delete-modal")
)

if(tbody.children.length === 0){
    noItems.style.display = "block";
}else{
    noItems.style.display = "none";
}

function delItem(id, button){
    currentId = id
    currentRow = button.closest("tr")

    deleteModal.show()
}

document.querySelector("#buttonDelete").addEventListener("click", async () => {
    const response = await fetch(`/Items/DeleteItem?id=${encodeURIComponent(currentId)}`,
        {
            method: "POST",
            headers:
            {
                "RequestVerificationToken": document.querySelector('input[name="__RequestVerificationToken"]').value
            }
        }
    )

    if(response.ok){
        currentRow.remove()
        deleteModal.close()

        if(tbody.children.length === 0){
            noItems.style.display = "block";
        }
    }else{
        alert("unable to delete the item!")
    }
})

async function getItems(input) {
    var response = await fetch(`/Items/GetItems?input=${encodeURIComponent(input)}`)

    console.log(response)

    if (!response.ok) {
        throw new Error("Impossibile prelevare gli items")
    }

    var result = await response.json()

    console.log(result.length)

    if (result.length !== 0) {
        inp.style.display = "block"
        noItems.style.display = "none"
        
        console.log(result)
        itemsInterface(result)
    } else {
        inp.style.display = "none"
        noItems.textContent = "No items found!"
        noItems.style.display = "block"
    }
}

function itemsInterface(res) {
    html = ""
    console.log(res)

    
    try {
        res.forEach(item => {
            console.log(item.name)
            html +=
                `
                <tr>
                    <td>${item.name}</td>
                    <td>${item.price}$</td>
                    <td>${item.serNum}</td>
                    <th>${item.categ}</th>
                    <td>
                        <a class="btn btn-secondary" asp-action="Edit" asp-route-id="${item.id}">Edit</a>
                        <button class="btn btn-secondary" onclick="delItem(${item.id}, this)">Delete</button>
                    </td>
                </tr>
                `
        })
    } catch (e) {
        console.log(e)
    }


    tbody.innerHTML = html
}

document.addEventListener("DOMContentLoaded", () => {
    

    inp.addEventListener("keyup", () => {
        getItems(inp.value);
    })
})
