var currentId
var currentRow
const tbody = document.querySelector(".tbody")
const noItems = document.querySelector(".noItems")
var html = ""
var inp = document.querySelector(".inp")
const btDel = document.querySelector("#buttonDelete")
const btCre = document.querySelector("#buttonCreate")
var bt = null

getItems("")

var deleteModal = new bootstrap.Modal(
    document.querySelector("#delete-modal")
)

var createModal = new bootstrap.Modal(
    document.querySelector("#create-modal")
) 

if(tbody.children.length === 0){
    noItems.style.display = "block";
}else{
    noItems.style.display = "none";
}

async function getItems(input) {
    var response = await fetch(`/Items/GetItems?input=${encodeURIComponent(input)}`)

    console.log(response)

    if (!response.ok) {
        throw new Error("Impossibile prelevare gli items")
    }

    var result = await response.json()

    console.log(result.length)

    if (result.length !== 0) {
        noItems.style.display = "none"
        
        console.log(result)
        itemsInterface(result)
    } else {
        tbody.innerHTML = ""
        noItems.textContent = "No items found!"
        noItems.style.display = "flex"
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
                <tr class="align-middle">
                    <td><img src="${item.image}" alt="Immagine di ${item.name ?? "Immagine"}" width="100" height="100"></td>
                    <td>${item.name}</td>
                    <td>${item.price}$</td>
                    <td>${item.serNum}</td>
                    <th>${item.categ}</th>
                    <td>
                        <a class="btn btn-secondary" href="/Items/Edit?id=${encodeURIComponent(item.id)}" id-item2="${item.id}">Edit</a>
                        <button class="btn btn-secondary bt-del" id-item="${item.id}">Delete</button>
                    </td>
                </tr>
                `
        })
    } catch (e) {
        console.log(e)
    }

    tbody.innerHTML = html
}

function delItem(id, button){
    currentId = id
    currentRow = button.closest("tr")

    deleteModal.show()
}

tbody.addEventListener("click", async event => {
    bt = event.target.closest(".bt-del")

    if(!bt){
        return
    }

    delItem(bt.getAttribute("id-item"), bt)
})

btDel.addEventListener("click", async () =>{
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
        deleteModal.hide()

        if (tbody.children.length === 0) {
            noItems.textContent = "No items found!"
            noItems.style.display = "flex";
        }
    }else{
        alert("unable to delete the item!")
    }
})

btCre.addEventListener("click", () =>{
    createModal.show()
})

document.addEventListener("DOMContentLoaded", () => {

    inp.addEventListener("keyup", () => {
        getItems(inp.value)
    })
})
